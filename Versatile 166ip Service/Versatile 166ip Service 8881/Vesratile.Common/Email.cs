using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;

namespace Versatile.Common
{
    public class EmailSettings
    {
        public bool SendEmail(string SenderEmail, string Password, int port, string hostAddress, bool slllStatus, string subject, string ToMailAddress, string CCmail, string BodyContent)
        {

            MailMessage m = new MailMessage();
            SmtpClient sc = new SmtpClient();
           
           
            try
            {
                m.From = new MailAddress(SenderEmail);
                
                string[] split2Email = ToMailAddress.Split(',');
                foreach (string EmailAdd in split2Email)
                {
                    if (EmailAdd != "")
                    {
                        m.To.Add(new MailAddress(EmailAdd));
                    }
                }
                if (CCmail != "")
                {
                    string[] split2CCEmail = CCmail.Split(',');
                    foreach (string EmailAdd in split2CCEmail)
                    {
                        if (EmailAdd != "")
                        {
                            m.CC.Add(new MailAddress(EmailAdd));
                        }
                    }
                }
                //similarly BCC
                m.Subject = subject;
                m.IsBodyHtml = true;
                m.Body = BodyContent;
                sc.Host = hostAddress;//"smtp.gmail.com";
                sc.Port = port;//gmail 587
                sc.Credentials = new System.Net.NetworkCredential(SenderEmail, Password);
                sc.EnableSsl = slllStatus;
                sc.Send(m);
                return true;

            }
            catch (Exception ec)
            {
                //ErrorLog.Log_Exception(ec, "Email Error");
                //System.Windows.Forms.MessageBox.Show(ec.Message + "/r/n" + ec.ToString());
                return false;
            }
        }
        public bool SendEmailwithAttacment(string SenderEmail, string Password, int port, string hostAddress, bool slllStatus, string subject, string ToMailAddress, string CCmail, string BodyContent, string attachmentPath)
        {
            MailMessage m = new MailMessage();
            SmtpClient sc = new SmtpClient();
            string[] split2Email = ToMailAddress.Split(',');
            string[] split2CCEmail = CCmail.Split(',');
            try
            {
                m.From = new MailAddress(SenderEmail);
                foreach (string EmailAdd in split2Email)
                {
                    if (EmailAdd != "")
                    {
                        m.To.Add(new MailAddress(EmailAdd));
                    }
                }
                foreach (string EmailAdd in split2CCEmail)
                {
                    if (EmailAdd != "")
                    {
                        m.CC.Add(new MailAddress(EmailAdd));
                    }
                }
                //similarly BCC
                m.Subject = subject;
                m.IsBodyHtml = true;
                m.Body = BodyContent;//
                

                System.Net.Mail.Attachment attachment;
                attachment = new System.Net.Mail.Attachment(attachmentPath);
                m.Attachments.Add(attachment);

                sc.Host = hostAddress;//"smtp.gmail.com";
                sc.Port = port;//gmail 587
                sc.Credentials = new System.Net.NetworkCredential(SenderEmail, Password);
                sc.EnableSsl = slllStatus;
                sc.Send(m);
                return true;

            }
            catch (Exception ec)
            {
               // ErrorLog.Log_Exception(ec, "Email Error");
                //System.Windows.Forms.MessageBox.Show(ec.Message + "/r/n" + ec.ToString());
                return false;
            }
       
        }
    }
}
