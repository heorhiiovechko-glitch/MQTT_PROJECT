using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Configuration;
using System.IO;
using System.Diagnostics;
using System.Web;
using System.Reflection;
using System.ComponentModel;


public static class ActionLog_db
{

    public static string LogDirectory = "";
    public static int PageCount_COMMON = 1;
    public static int PageCount_Service = 1;
    public static int PageCount = 0;

    public static bool Log(string Ip_Address, Enum value, string process, string status, string FolderName)
    {
        bool Status = false;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\EventLog_db\\" + FolderName + "\\" + LogFileName_D(DateTime.Now) + "\\";

        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog_db\\" + LogFileName(DateTime.Now) + "\\";
        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS"||FolderName == "STATUS")
        {
            Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog_db\\" + FolderName + "\\";
        }
        
        if (CheckCreateLogDirectory(Log_Directory))
        {

            string action = GetEnumDescription(value);
            string logLine = BuildEventLog_dbLine(Ip_Address, action, process, status, FolderName);

            if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "STATUS")
                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + (FolderName == "COMMON" ? PageCount_COMMON : PageCount_Service) + ".txt");//+ LogFileName_DT(DateTime.Now) + "_"
            else
                LogDirectory = (Log_Directory + FolderName + ".txt");



            try
            {
                //1Mb = 1048576;
                if (File.Exists(LogDirectory))
                {
                    FileInfo fi = new FileInfo(LogDirectory);
                    var size = fi.Length;
                    if (size > 5242880)
                    {
                        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "STATUS")
                        {

                            if (FolderName == "COMMON") { PageCount_COMMON++; } else { PageCount_Service++; }

                            LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + (FolderName == "COMMON" ? PageCount_COMMON : PageCount_Service) + ".txt");
                        }
                        else
                        {
                            PageCount++;
                            LogDirectory = (Log_Directory + "\\" + "_" + PageCount + ".txt");
                        }
                    }
                }
            }
            catch (Exception ec1)
            {
                ErrorLog_db.Log_Exception(ec1, ec1.Message);
            }
            //oldLogDirectory = LogDirectory;

            lock (typeof(ActionLog_db))
            {
                StreamWriter oStreamWriter = null;
                try
                {
                    oStreamWriter = new StreamWriter(LogDirectory, true);
                    oStreamWriter.WriteLine(logLine);
                    Status = true;
                }
                catch
                {

                }
                finally
                {
                    if (oStreamWriter != null)
                    {
                        oStreamWriter.Close();
                    }
                }
            }
        }
        return Status;
    }

    private static bool CheckCreateLogDirectory(string LogPath)
    {
        bool loggingDirectoryExists = false;
        try
        {

            DirectoryInfo oDirectoryInfo = new DirectoryInfo(LogPath);
            if (oDirectoryInfo.Exists)
            {
                loggingDirectoryExists = true;
            }
            else
            {
                try
                {
                    Directory.CreateDirectory(LogPath);
                    loggingDirectoryExists = true;
                }
                catch (Exception err1)
                {
                    int k = 0; // Logging failure
                    k++;
                }
            }
        }
        catch (Exception err1) { int k = 0; k++; }
        return loggingDirectoryExists;
    }

    private static string BuildEventLog_dbLine(string Ip_Address, string actionName, string process, string status, string FolderName)
    {
        DateTimeOffset dateTime = DateTime.Now;

        StringBuilder loglineStringBuilder = new StringBuilder();

        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS")
        {
            loglineStringBuilder.Append("[" + dateTime.ToString("dd.MM.yyyy HH:mm:ss ") + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }
        else
        {
            loglineStringBuilder.Append("[" + dateTime.ToString() + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            //loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            //loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }

        return loglineStringBuilder.ToString();
    }

    private static string LogFileName(DateTime CurrentDate)
    {
        return CurrentDate.ToString("dd_MM_yyyy");
    }
    public static string GetEnumDescription(Enum value)
    {
        FieldInfo fi = value.GetType().GetField(value.ToString());

        DescriptionAttribute[] attributes =
            (DescriptionAttribute[])fi.GetCustomAttributes(typeof(DescriptionAttribute), false);

        if (attributes != null && attributes.Length > 0)
            return attributes[0].Description;
        else
            return value.ToString();
    }
}

