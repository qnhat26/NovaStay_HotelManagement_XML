using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using NovaStay.Data;
using NovaStay.Models;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace NovaStay.Services;

public class XmlService(HotelDbContext db, IConfiguration cfg, IWebHostEnvironment env)
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static XAttribute A(string n, object? v) => new(n, v ?? "");

    static string Str(XElement e, string a) => ((string?) e.Attribute(a) ?? "").Trim();

    static decimal Dec(XElement e, string a) => decimal.TryParse(Str(e, a), NumberStyles.AllowDecimalPoint, Inv,
        out var d) ? d : throw new InvalidOperationException("Số không hợp lệ: " + a);

    static XmlReaderSettings Safe() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2_000_000
    };

    public static XDocument Read(Stream stream)
    {
        using var r = XmlReader.Create(stream, Safe());
        return XDocument.Load(r);
    }

    public static byte[] Bytes(XDocument doc)
    {
        using var m = new MemoryStream();
        using (var w = XmlWriter.Create(m, new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true
        })) doc.Save(w);
        return m.ToArray();
    }

    public async Task<XDocument> ExportAsync(string kind)
    {
        switch (kind)
        {
            case "customers":
                return new XDocument(new XElement("KhachHang", (await db.Customers.AsNoTracking().ToListAsync())
                    .Select(c => new XElement("Khach", A("MaKH", c.Code), A("HoTen", c.FullName), A("SDT", c.Phone),
                    A("Email", c.Email), A("CCCD", c.IdentityNumber), A("DiaChi", c.Address)))));
            case "rooms":
                return new XDocument(new XElement("PhongList", (await db.Rooms.Include(r => r.RoomType).AsNoTracking()
                    .ToListAsync()).Select(r => new XElement("Room", A("MaPhong", r.Code), A("TenPhong", r.Name),
                    A("LoaiPhong", r.RoomType!.Name), A("MaLoai", r.RoomType.Code), A("GiaPhong", r.NightlyRate), A("Tang",
                    r.Floor), A("TrangThai", Labels.Condition(r.Condition))))));
            case "services":
                return new XDocument(new XElement("DichVuList", (await db.HotelServices.AsNoTracking().ToListAsync())
                    .Select(s => ServiceNode(s.Code, s.Name, s.Price, s.Unit, s.IsActive))));
            case "bookings":
                return new XDocument(new XElement("DatPhongList", (await db.Bookings.Include(b => b.Customer)
                    .Include(b => b.Room).Include(b => b.Usages).ThenInclude(u => u.HotelService).Include(b => b.Invoice)
                    .AsNoTracking().ToListAsync()).Select(b => new XElement("DatPhong", A("MaDatPhong", b.Code), A("MaKH",
                    b.Customer.Code), A("MaPhong", b.Room.Code), A("NgayNhan", b.Arrival.ToString("yyyy-MM-dd")),
                    A("NgayTra", b.Departure.ToString("yyyy-MM-dd")), A("SoNguoi", b.Guests), A("GiaPhong", b.NightlyRate),
                    A("TrangThai", Labels.Status(b.Status)), A("TongTien", b.Total), new XElement("ChiTietDichVu", b.Usages
                    .Select(u => new XElement("ChiTiet", A("MaDV", u.HotelService.Code), A("SoLuong", u.Quantity),
                    A("DonGia", u.UnitPrice), A("NgaySuDung", u.UsedAt)))), b.Invoice == null ? null : new XElement("HoaDon",
                    A("MaHoaDon", b.Invoice.Code), A("TongTien", b.Invoice.Total), A("DaThanhToan",
                    b.Invoice.PaidAt != null))))));
            default:
                throw new InvalidOperationException("Loại dữ liệu không hợp lệ.");
        }
    }

    static XElement ServiceNode(string code, string name, decimal price, string unit, bool active) => new("DichVu", A("MaDV",
        code), A("TenDV", name), A("DonGia", price), A("DonViTinh", unit), A("TrangThai",
        active ? "Đang cung cấp" : "Ngừng cung cấp"));

    static void Validate(object entity)
    {
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(entity, new ValidationContext(entity), results, true))
            throw new InvalidOperationException(string.Join("; ", results.Select(r => r.ErrorMessage)));
    }

    public async Task<string> ImportAsync(string kind, XDocument doc)
    {
        var (rootName, childName) = kind switch
        {
            "customers" => ("KhachHang", "Khach"),
            "rooms" => ("PhongList", "Room"),
            "services" => ("DichVuList", "DichVu"),
            _ => throw new InvalidOperationException("Chỉ nhập danh mục.")
        };
        if (doc.Root?.Name != rootName || doc.Root.Elements().Any(e => e.Name != childName))
            throw new InvalidOperationException("Cấu trúc XML không đúng.");
        var elements = doc.Root.Elements().ToList();
        if (elements.Count == 0 || elements.Count > 1000)
            throw new InvalidOperationException("Tệp cần từ 1 đến 1000 bản ghi.");
        // Danh mục sử dụng thuộc tính XML, không chứa phần tử hoặc văn bản lồng.
        if (doc.Root.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value)) || elements.Any(e =>
            e.HasElements || !string.IsNullOrWhiteSpace(e.Value)))
            throw new InvalidOperationException("Cấu trúc XML không đúng: bản ghi danh mục không được chứa phần tử con hoặc văn bản lồng.");
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int added = 0, updated = 0;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // XmlDocument dùng cho khách hàng, XDocument cho phòng và dịch vụ.
        if (kind == "customers")
        {
            var dom = new XmlDocument
            {
                XmlResolver = null
            };
            using (var r = doc.CreateReader())
                dom.Load(r);
            elements = dom.DocumentElement!.ChildNodes.OfType<XmlElement>().Select(n => XElement.Parse(n.OuterXml)).ToList();
        }
        foreach (var e in elements)
        {
            var code = Str(e, kind == "customers" ? "MaKH" : kind == "rooms" ? "MaPhong" : "MaDV").ToUpperInvariant();
            if (!codes.Add(code))
                throw new InvalidOperationException("Trùng mã trong tệp: " + code);
            if (kind == "customers")
            {
                var c = await db.Customers.SingleOrDefaultAsync(x => x.Code == code);
                if (c == null)
                {
                    c = new Customer
                    {
                        Code = code
                    };
                    db.Customers.Add(c);
                    added++;
                }
                else
                    updated++;
                c.FullName = Str(e, "HoTen");
                c.Phone = Null(Str(e, "SDT"));
                c.Email = Null(Str(e, "Email"));
                c.IdentityNumber = Null(Str(e, "CCCD"));
                c.Address = Null(Str(e, "DiaChi"));
                Validate(c);
            }
            else if (kind == "rooms")
            {
                // Kiểm tra trạng thái cho cả phòng mới và phòng đã tồn tại.
                var condition = Str(e, "TrangThai") switch
                {
                    "Trống" or "Sẵn sàng" => RoomCondition.Ready,
                    "Chờ dọn" => RoomCondition.Cleaning,
                    "Bảo trì" => RoomCondition.Maintenance,
                    _ => throw new InvalidOperationException("Trạng thái phòng không hợp lệ: " + code)
                };
                var typeCode = Str(e, "MaLoai");
                var typeName = Str(e, "LoaiPhong");
                var type = await db.RoomTypes.FirstOrDefaultAsync(t =>
                    typeCode != "" ? t.Code == typeCode : t.Name == typeName)
                    ?? throw new InvalidOperationException("Loại phòng chưa có: " + typeName);
                var r = await db.Rooms.SingleOrDefaultAsync(x => x.Code == code);
                if (r == null)
                {
                    r = new Room
                    {
                        Code = code
                    };
                    db.Rooms.Add(r);
                    added++;
                }
                else
                {
                    updated++;
                    if (await db.Bookings.AnyAsync(b => b.RoomId == r.Id && (b.Status == BookingStatus.Reserved
                        || b.Status == BookingStatus.CheckedIn) && b.Guests > type.Capacity))
                        throw new InvalidOperationException("Sức chứa không đủ cho lịch hiện tại.");
                }
                r.Name = Str(e, "TenPhong");
                r.RoomTypeId = type.Id;
                r.NightlyRate = Dec(e, "GiaPhong");
                if (e.Attribute("Tang") != null)
                {
                    if (!int.TryParse(Str(e, "Tang"), out var floor))
                        throw new InvalidOperationException("Tầng không hợp lệ.");
                    r.Floor = floor;
                }
                // Không ghi đè trạng thái vận hành phòng hiện có bằng dữ liệu XML.
                if (r.Id == 0)
                    r.Condition = condition;
                Validate(r);
            }
            else
            {
                var s = await db.HotelServices.SingleOrDefaultAsync(x => x.Code == code);
                if (s == null)
                {
                    s = new HotelService
                    {
                        Code = code
                    };
                    db.HotelServices.Add(s);
                    added++;
                }
                else
                    updated++;
                s.Name = Str(e, "TenDV");
                s.Price = Dec(e, "DonGia");
                s.Unit = Str(e, "DonViTinh");
                var status = Str(e, "TrangThai");
                if (status != "Đang cung cấp" && status != "Ngừng cung cấp")
                    throw new InvalidOperationException("Trạng thái dịch vụ không hợp lệ.");
                s.IsActive = status == "Đang cung cấp";
                Validate(s);
            }
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return $"Đã thêm {added}, cập nhật {updated} bản ghi.";
    }

    static string? Null(string s) => string.IsNullOrEmpty(s) ? null : s;

    public async Task<XDocument> ReadMySqlAsync()
    {
        var cs = cfg.GetConnectionString("MySqlSource");
        if (string.IsNullOrWhiteSpace(cs))
            throw new InvalidOperationException("Chưa cấu hình kết nối MySqlSource.");
        await using var conn = new MySqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT MaDV,TenDV,DonGia,DonViTinh,TrangThai FROM DichVu ORDER BY MaDV LIMIT 1001", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        var root = new XElement("DichVuList");
        while (await reader.ReadAsync())
            root.Add(new XElement("DichVu", A("MaDV", reader.GetString(0)), A("TenDV", reader.GetString(1)), A("DonGia",
                reader.GetDecimal(2)), A("DonViTinh", reader.GetString(3)), A("TrangThai", reader.GetString(4))));
        return new XDocument(root);
    }

    public async Task<XDocument> RevenueAsync(DateTime from, DateTime to)
    {
        var end = to.Date.AddDays(1);
        var list = await db.Invoices.Include(i => i.Booking).ThenInclude(b => b.Room).Where(i => i.PaidAt >= from.Date
            && i.PaidAt < end).AsNoTracking().ToListAsync();
        var rows = new XElement("Rows", list.Select(i => new XElement("Row", A("Room", i.Booking.Room.Code), A("Amount",
            i.Total))));
        return new XDocument(new XElement("Revenue", A("From", from.ToString("dd/MM/yyyy")), A("To",
            to.ToString("dd/MM/yyyy")), A("Total", list.Sum(i => i.Total)), A("Count", list.Count),
            rows.Elements("Row").GroupBy(e => Str(e, "Room")).OrderBy(g => g.Key).Select(g => new XElement("Room", A("Code",
            g.Key), A("Count", g.Count()), A("Total", g.Sum(e => Dec(e, "Amount")))))));
    }

    public byte[] Transform(XDocument doc, string template = "Revenue.xslt")
    {
        var xslt = new XslCompiledTransform();
        using (var r = XmlReader.Create(Path.Combine(env.ContentRootPath, "Data", template), Safe()))
            xslt.Load(r, XsltSettings.Default, null);
        using var input = doc.CreateReader();
        using var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, xslt.OutputSettings))
            xslt.Transform(input, w);
        return ms.ToArray();
    }
}
