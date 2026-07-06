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


public static class ActionLog_Common
{

    public static string LogDirectory = "";
    public static int PageCount_COMMON = 1;
    public static int PageCount = 1;
   
    public static bool Log(string Ip_Address, Enum value, string process, string status,string FolderName)
    {
        bool Status = false;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\EventLog\\" + FolderName + "\\" + LogFileName_D(DateTime.Now) + "\\";

        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + LogFileName(DateTime.Now) + "\\"  + FolderName + "\\";
        if (FolderName == "COMMON" || FolderName == "SERVICE")
        {
            Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\"+ FolderName + "\\";
        }
        CheckCreateLogDirectory(Log_Directory);
        string action = GetEnumDescription(value);
        string logLine = BuildEventLogLine(Ip_Address, action, process, status,FolderName);

        if (FolderName == "COMMON" || FolderName == "SERVICE")
            LogDirectory = (Log_Directory + "Log_" + PageCount_COMMON + ".txt");//+ LogFileName_DT(DateTime.Now) + "_"
        else
            LogDirectory = (Log_Directory + "Log_" + PageCount + ".txt");
        
        try
        {
            FileInfo fi = new FileInfo(LogDirectory);
            var size = fi.Length;
            if (size > 2097152)
            {
                if (FolderName == "COMMON")
                {
                    PageCount_COMMON++;
                    LogDirectory = (Log_Directory + "Log_" + PageCount_COMMON + ".txt");
                }
                else
                {
                    PageCount++;
                    LogDirectory = (Log_Directory + "Log_"+ PageCount + ".txt");
                }
            }
        }
        catch 
        {
            if (FolderName == "COMMON")
            {
                PageCount_COMMON = 1; LogDirectory = (Log_Directory + "Log_" + PageCount_COMMON + ".txt"); //s_no_Common = 1;
            }
            else
            {
                PageCount = 1; LogDirectory = (Log_Directory + "Log_" + PageCount + ".txt"); //s_no = 1;
            }
        }
        //oldLogDirectory = LogDirectory;

        lock (typeof(ActionLog_Common))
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
        return Status;
    }
    
    private static bool CheckCreateLogDirectory(string LogPath)
    {
        bool loggingDirectoryExists = false;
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
            catch
            {
                // Logging failure
            }
        }
        return loggingDirectoryExists;
    }

    private static string BuildEventLogLine(string Ip_Address, string actionName, string process, string status,string FolderName)
    {
        DateTimeOffset dateTime = DateTime.Now;

        StringBuilder loglineStringBuilder = new StringBuilder();

        if (FolderName == "COMMON")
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

