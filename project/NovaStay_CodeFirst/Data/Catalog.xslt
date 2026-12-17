<?xml version='1.0' encoding='utf-8'?>
<xsl:stylesheet xmlns:xsl="http://www.w3.org/1999/XSL/Transform" version="1.0">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <title>Danh mục NovaStay</title>
        <style>body{font:16px system-ui;margin:40px;color:#17383b}table{width:100%;border-collapse:collapse}th,td{padding:10px;text-align:left;border-bottom:1px solid #ddd}th{background:#e7f3ed}</style>
      </head>
      <body>
        <xsl:choose>
          <xsl:when test="KhachHang">
            <h1>Danh sách khách hàng</h1>
            <table>
              <tr>
                <th>Mã</th>
                <th>Họ tên</th>
                <th>Điện thoại</th>
                <th>Email</th>
                <th>Địa chỉ</th>
              </tr>
              <xsl:for-each select="KhachHang/Khach">
                <tr>
                  <td>
                    <xsl:value-of select="@MaKH"/>
                  </td>
                  <td>
                    <xsl:value-of select="@HoTen"/>
                  </td>
                  <td>
                    <xsl:value-of select="@SDT"/>
                  </td>
                  <td>
                    <xsl:value-of select="@Email"/>
                  </td>
                  <td>
                    <xsl:value-of select="@DiaChi"/>
                  </td>
                </tr>
              </xsl:for-each>
            </table>
          </xsl:when>
          <xsl:otherwise>
            <h1>Danh mục dịch vụ</h1>
            <table>
              <tr>
                <th>Mã</th>
                <th>Tên dịch vụ</th>
                <th>Giá</th>
                <th>Đơn vị</th>
                <th>Trạng thái</th>
              </tr>
              <xsl:for-each select="DichVuList/DichVu">
                <tr>
                  <td>
                    <xsl:value-of select="@MaDV"/>
                  </td>
                  <td>
                    <xsl:value-of select="@TenDV"/>
                  </td>
                  <td>
                    <xsl:value-of select="@DonGia"/>
                  </td>
                  <td>
                    <xsl:value-of select="@DonViTinh"/>
                  </td>
                  <td>
                    <xsl:value-of select="@TrangThai"/>
                  </td>
                </tr>
              </xsl:for-each>
            </table>
          </xsl:otherwise>
        </xsl:choose>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
