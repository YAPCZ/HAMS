using System.Net;
using System.Net.Mail;

public class EmailSender(IConfiguration cf)
{
    public void SendEmail(MailMessage message)
    {
        string smtpHost = cf["Smtp:Host"] ?? "";
        var smtpPort = cf.GetValue<int>("Smtp:Port");
        var smtpUsername = cf["Smtp:Username"] ?? "";
        var smtpPassword = cf["Smtp:Password"] ?? "";

        message.From = new MailAddress(smtpUsername);
        
        using var smtp = new SmtpClient(smtpHost, smtpPort)
        {
            Host = smtpHost,
            Port = smtpPort,
            EnableSsl = true,
            Credentials = new NetworkCredential(smtpUsername, smtpPassword)
        };

        smtp.Send(message);
    }
}