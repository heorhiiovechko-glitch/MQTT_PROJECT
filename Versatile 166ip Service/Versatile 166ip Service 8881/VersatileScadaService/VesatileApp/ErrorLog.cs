using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Configuration;
using System.IO;
using System.Diagnostics;
using System.Web;

public static class ErrorLog
{
    private static string LogDirectory = "";
    private static int PageCount = 1;
    public static void Log1(Exception exception)//WriteErrorLog
    {
        /*-----------------------------------------------------------------------------------------------
        Function Name   : Log
        Arguments	    : exception
        Return Type     : void
        Description	    : Logs the Exception in a log file which is generated in the name of the aspx page
                          Displays a standard error message in Master Page header
        -----------------------------------------------------------------------------------------------*/
        string strFileName = "Log_" + DateTime.Today.ToString("dddd, MMMM dd, yyyy");
        //string LogDirectory = System.Windows.Forms.Application.ExecutablePath + "\\ErrorLog\\" + LogFileName_D(DateTime.Now) + "\\";
        string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\ErrorLog\\" + LogFileName_D(DateTime.Now) + "\\";
        CheckCreateLogDirectory(Log_Directory);
        string strErrorLogPath = (LogDirectory + "Log_" + strFileName + ".txt");

        LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
        try
        {
            FileInfo fi = new FileInfo(Log_Directory);
            var size = fi.Length;
            if (size > 2097152)
            {
                PageCount++;
                LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
            }
        }
        catch { PageCount = 1; LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt"); }
        ;
        string strErrorSrcFileName = "";//Path.GetFileNameWithoutExtension(HttpContext.Current.Request.CurrentExecutionFilePath);
        string strMethodName = new StackTrace().GetFrame(1).GetMethod().Name;
        //System.Windows.Forms.MessageBox.Show(exception.ToString()); 
        string strErrorMessage;
        TextWriter twErrorFile;

        strErrorMessage = (DateTime.Now.ToString() + "\r\n"); ;
        strErrorMessage += "File Name     :" + strErrorSrcFileName + "\r\n";
        strErrorMessage += "Method Name   :" + strMethodName + "\r\n";
        strErrorMessage += "Error Text    :" + exception.Message + "\r\n";
        strErrorMessage += "Error Desc    :" + exception.StackTrace + "\r\n";
        strErrorMessage += "-----------------------------------------------------------------------------------------------------------------------------------------------" + "\r\n";
        twErrorFile = File.AppendText(strErrorLogPath);
        twErrorFile.WriteLine(strErrorMessage);
        twErrorFile.Close();
    }

    public static bool Log(string ex,string formName)
    {
        bool Status = false;
        string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\ErrorLog\\" + LogFileName(DateTime.Now) + "\\";
       // LogDirectory = LogDirectory.Replace(".EXE", "\\ErrorLog\\");
        DateTime CurrentDateTime = DateTime.Now;
        string CurrentDateTimeString = CurrentDateTime.ToString();
        CheckCreateLogDirectory(Log_Directory);
        string logLine = BuildLogLine(ex, CurrentDateTime,formName);
       // LogDirectory = (LogDirectory + "Log_" + LogFileName(DateTime.Now) + ".txt");
        LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
        try
        {
            FileInfo fi = new FileInfo(Log_Directory);
            var size = fi.Length;
            if (size > 2097152)
            {
                PageCount++;
                LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
            }
        }
        catch { PageCount = 1; LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt"); }
        ;
        lock (typeof(ErrorLog))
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
    public static bool Log_Exception(Exception ex, string formName)
    {
        bool Status = false;
        string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\ErrorLog\\" + LogFileName(DateTime.Now) + "\\";
        // LogDirectory = LogDirectory.Replace(".EXE", "\\ErrorLog\\");
        DateTime CurrentDateTime = DateTime.Now;
        string CurrentDateTimeString = CurrentDateTime.ToString();
        CheckCreateLogDirectory(Log_Directory);
        string logLine = BuildLogLine_Exception(ex, CurrentDateTime, formName);
        // LogDirectory = (LogDirectory + "Log_" + LogFileName(DateTime.Now) + ".txt");
        LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
        try
        {
            FileInfo fi = new FileInfo(Log_Directory);
            var size = fi.Length;
            if (size > 2097152)
            {
                PageCount++;
                LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt");
            }
        }
        catch { PageCount = 1; LogDirectory = (Log_Directory + "Log_" + LogFileName_D(DateTime.Now) + "_" + PageCount + ".txt"); }
        ;
        lock (typeof(ErrorLog))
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

    private static string BuildLogLine(string ex, DateTime CurrentDateTime,string formName)
    {
        string strMethodName = ex;
        StringBuilder loglineStringBuilder = new StringBuilder();
        loglineStringBuilder.Append((DateTime.Now.ToString() + "\r\n"));
        loglineStringBuilder.Append("Form Name     :" + formName + "\r\n");
        loglineStringBuilder.Append("Method Name   :" + strMethodName + "\r\n");
        loglineStringBuilder.Append("Error Text    :" + ex + "\r\n");
        loglineStringBuilder.Append("-----------------------------------------------------------------------------------------------------------------------------------------------" + "\r\n");
        

        return loglineStringBuilder.ToString();
    }
    private static string BuildLogLine_Exception(Exception ex, DateTime CurrentDateTime, string formName)
    {
        string strMethodName = ex.TargetSite.Name;
        StringBuilder loglineStringBuilder = new StringBuilder();
        loglineStringBuilder.Append((DateTime.Now.ToString() + "\r\n"));
        loglineStringBuilder.Append("Form Name     :" + formName + "\r\n");
        loglineStringBuilder.Append("Method Name   :" + strMethodName + "\r\n");
        loglineStringBuilder.Append("Error Text    :" + ex.Message + "\r\n");
        loglineStringBuilder.Append("Error Desc    :" + ex.StackTrace + "\r\n");
        loglineStringBuilder.Append("-----------------------------------------------------------------------------------------------------------------------------------------------" + "\r\n");


        return loglineStringBuilder.ToString();
    }



    /// <summary>
    /// Custom DateTimeFormat
    /// </summary>
    /// <param name="CurrentDateTime"></param>
    /// <returns></returns>
    public static string LogFileEntryDateTime(DateTime CurrentDateTime)
    {
        return CurrentDateTime.ToString("dd-MM-yyyy HH:mm:ss");
    }
    public static string LogFileName_D(DateTime CurrentDate)
    {
        return CurrentDate.ToString("dd_MM_yyyy_HH");
    }
    private static string LogFileName(DateTime CurrentDateTime)
    {
        return CurrentDateTime.ToString("dd_MM_yyyy");
    }
}

