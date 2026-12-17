<?xml version='1.0' encoding='utf-8'?>
<xsl:stylesheet xmlns:xsl="http://www.w3.org/1999/XSL/Transform" version="1.0">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/Revenue">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <title>NovaStay | Báo cáo</title>
        <style>body{font:16px system-ui;margin:50px;color:#17383b}h1{font-size:30px}table{border-collapse:collapse;width:100%}td,th{padding:14px;border-bottom:1px solid #ddd;text-align:left}th{background:#e7f3ed}</style>
      </head>
      <body>
        <h1>Báo cáo doanh thu đã thanh toán</h1>
        <p>Từ <xsl:value-of select="@From"/> đến <xsl:value-of select="@To"/></p>
        <h2><xsl:value-of select="format-number(@Total,'#,##0')"/> VND</h2>
        <p>Số hóa đơn: <xsl:value-of select="@Count"/></p>
        <table>
          <thead>
            <tr>
              <th>Phòng</th>
              <th>Số hóa đơn</th>
              <th>Doanh thu (VND)</th>
            </tr>
          </thead>
          <tbody>
            <xsl:for-each select="Room">
              <tr>
                <td>
                  <xsl:value-of select="@Code"/>
                </td>
                <td>
                  <xsl:value-of select="@Count"/>
                </td>
                <td>
                  <xsl:value-of select="format-number(@Total,'#,##0')"/>
                </td>
              </tr>
            </xsl:for-each>
          </tbody>
        </table>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
