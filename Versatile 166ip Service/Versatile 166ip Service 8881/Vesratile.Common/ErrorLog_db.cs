using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Configuration;
using System.IO;
using System.Diagnostics;
using System.Web;

public static class ErrorLog_db
{
    private static string LogDirectory = "";
    private static int PageCount = 1;

    public static bool Log(string ex,string formName)
    {
        bool Status = false;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\ErrorLog\\" + LogFileName(DateTime.Now) + "\\";
        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log_8881\\ErrorLog\\";
        DateTime CurrentDateTime = DateTime.Now;
        string CurrentDateTimeString = CurrentDateTime.ToString();

        CheckCreateLogDirectory(Log_Directory);
        string logLine = BuildLogLine(ex, CurrentDateTime,formName);
        LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
        try
        {
            FileInfo fi = new FileInfo(LogDirectory);
            var size = fi.Length;
            if (size > 5242880)
            {
                PageCount++;
                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
            }
        }
        catch { PageCount = 1; LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt"); }
        ;
        lock (typeof(ErrorLog_db))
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
    private static string BuildLogLine(string ex, DateTime CurrentDateTime, string formName)
    {
        string strMethodName = ex;
        StringBuilder loglineStringBuilder = new StringBuilder();
        loglineStringBuilder.Append((DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss ") + "\r\n"));
        loglineStringBuilder.Append("Event Name     :" + formName + "\r\n");
        loglineStringBuilder.Append("Method Name   :" + strMethodName + "\r\n");
        loglineStringBuilder.Append("Error Text    :" + ex + "\r\n");
        loglineStringBuilder.Append("-----------------------------------------------------------------------------------------------------------------------------------------------" + "\r\n");


        return loglineStringBuilder.ToString();
    }
    
    public static bool Log_Exception(Exception ex, string formName)
    {
        bool Status = false;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\ErrorLog\\" + LogFileName(DateTime.Now) + "\\";
        string Log_Directory = @"C:\\inetpub\\wwwroot \\versatile_log_8881\\ErrorLog\\" ;
        DateTime CurrentDateTime = DateTime.Now;
        string CurrentDateTimeString = CurrentDateTime.ToString();
        CheckCreateLogDirectory(Log_Directory);
        string logLine = BuildLogLine_Exception(ex, CurrentDateTime, formName);
        LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
        try
        {
            FileInfo fi = new FileInfo(LogDirectory);
            var size = fi.Length;
            if (size > 2097152)
            {
                PageCount++;
                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
            }
        }
        catch { PageCount = 1; LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt"); }
        ;
        lock (typeof(ErrorLog_db))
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
    private static string BuildLogLine_Exception(Exception ex, DateTime CurrentDateTime, string formName)
    {
        string strMethodName = ex.TargetSite.Name;
        StringBuilder loglineStringBuilder = new StringBuilder();
        loglineStringBuilder.Append((DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss ") + "\r\n"));
        loglineStringBuilder.Append("Exception Name     :" + formName + "\r\n");
        loglineStringBuilder.Append("Method Name   :" + strMethodName + "\r\n");
        loglineStringBuilder.Append("Error Text    :" + ex.Message + "\r\n");
        loglineStringBuilder.Append("Error Desc    :" + ex.StackTrace + "\r\n");
        loglineStringBuilder.Append("-----------------------------------------------------------------------------------------------------------------------------------------------" + "\r\n");


        return loglineStringBuilder.ToString();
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

    public static string LogFileEntryDateTime(DateTime CurrentDateTime)
    {
        return CurrentDateTime.ToString("dd-MM-yyyy HH:mm:ss");
    }
    
    private static string LogFileName(DateTime CurrentDateTime)
    {
        return CurrentDateTime.ToString("dd_MM_yyyy");
    }
}

