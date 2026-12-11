<h1 style="margin:0 0 16px;font-size:24px;line-height:30px;font-weight:700;color:#12203a;">{{ model.title | html.escape }}</h1>
<p style="margin:0 0 28px;font-size:16px;line-height:24px;color:#38445e;">{{ model.body | html.escape }}</p>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#2743d6" style="border-radius:10px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:14px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;">{{ L "Email:Notification:Button" }}</a>
    </td>
  </tr>
</table>
<p style="margin:0;font-size:14px;line-height:21px;color:#6b7690;">{{ L "Email:Notification:TurnOff" }}</p>
