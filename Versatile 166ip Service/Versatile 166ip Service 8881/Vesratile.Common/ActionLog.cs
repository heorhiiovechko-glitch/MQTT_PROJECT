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


public static class ActionLog
{

    public static string LogDirectory = "";
    public static int PageCount_COMMON = 1;
    public static int PageCount_Service = 1;
    public static int PageCount = 0;

    public static bool Log_TestA(string Ip_Address, Enum value, string process, string status, string FolderName)
    {
        bool Status = false;
        string TypeSplit1 = string.Empty;
        string TypeSplit2 = string.Empty;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\EventLog\\" + FolderName + "\\" + LogFileName_D(DateTime.Now) + "\\";

        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + LogFileName(DateTime.Now) + "\\";
        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
        {
            Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + FolderName + "\\";
        }
        else
        {
            if (FolderName.IndexOf("SMSLOG") != -1)
            {
                // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\SMSLOG\\";
                Log_Directory = Log_Directory + "SMSLOG\\";
                TypeSplit2 = FolderName;
            }
            else if (FolderName.IndexOf("Type") != -1)
            {
                TypeSplit1 = FolderName.Split('_')[0];
                TypeSplit2 = FolderName.Split('_')[1];
                // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\"+TypeSplit1.ToString()+"\\";
                Log_Directory = Log_Directory + TypeSplit1.ToString() + "\\";
            }
            else
            {
                TypeSplit2 = FolderName;
            }

        }

        if (CheckCreateLogDirectory(Log_Directory))
        {

            string action = GetEnumDescription(value);
            string logLine = BuildEventLogLine(Ip_Address, action, process, status, FolderName);

            if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + (FolderName == "COMMON" ? PageCount_COMMON : PageCount_Service) + ".txt");//+ LogFileName_DT(DateTime.Now) + "_"
            else
            {
                LogDirectory = (Log_Directory + TypeSplit2 + ".txt");
            }



            try
            {
                //1Mb = 1048576;
                if (File.Exists(LogDirectory))
                {
                    FileInfo fi = new FileInfo(LogDirectory);
                    var size = fi.Length;
                    if (size > 5242880)
                    {
                        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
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
                ErrorLog.Log_Exception(ec1, ec1.Message);
            }
            //oldLogDirectory = LogDirectory;

            lock (typeof(ActionLog))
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

    public static bool Log(string Ip_Address, Enum value, string process, string status, string FolderName)
    {
        //return new ActionLogNew().Log(Ip_Address, value, process, status, FolderName);

        bool Status = false;
        string TypeSplit1 = string.Empty;
        string TypeSplit2 = string.Empty;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\EventLog\\" + FolderName + "\\" + LogFileName_D(DateTime.Now) + "\\";

        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + LogFileName(DateTime.Now) + "\\";
        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
        {
            Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + FolderName + "\\";
        }
        else
        {
            if (FolderName.IndexOf("SMSLOG") != -1)
            {
                // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\SMSLOG\\";
                Log_Directory = Log_Directory + "SMSLOG\\";
                TypeSplit2 = FolderName;
            }
            else if (FolderName.IndexOf("Type") != -1)
            {
                TypeSplit1 = FolderName.Split('_')[0];
                TypeSplit2 = FolderName.Split('_')[1];
                // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\"+TypeSplit1.ToString()+"\\";
                Log_Directory = Log_Directory + TypeSplit1.ToString() + "\\";
            }
            else
            {
                TypeSplit2 = FolderName;
            }

        }

        if (CheckCreateLogDirectory(Log_Directory))
        {

            string action = GetEnumDescription(value);
            string logLine = BuildEventLogLine(Ip_Address, action, process, status, FolderName);

            if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + (FolderName == "COMMON" ? PageCount_COMMON : PageCount_Service) + ".txt");//+ LogFileName_DT(DateTime.Now) + "_"
            else
            {
                LogDirectory = (Log_Directory + TypeSplit2 + ".txt");
            }



            try
            {
                //1Mb = 1048576;
                if (File.Exists(LogDirectory))
                {
                    FileInfo fi = new FileInfo(LogDirectory);
                    var size = fi.Length;
                    if (size > 5242880)
                    {
                        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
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
                ErrorLog.Log_Exception(ec1, ec1.Message);
            }
            //oldLogDirectory = LogDirectory;

            lock (typeof(ActionLog))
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

    private static string BuildEventLogLine(string Ip_Address, string actionName, string process, string status, string FolderName)
    {
        DateTimeOffset dateTime = DateTime.Now;

        StringBuilder loglineStringBuilder = new StringBuilder();

        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
        {
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("[" + dateTime.ToString("dd.MM.yyyy HH:mm:ss ") + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }
        else if (FolderName.IndexOf("SMSLOG") != -1)
        {
            loglineStringBuilder.Append("[" + dateTime.ToString("dd.MM.yyyy HH:mm:ss ") + "]" + "\t");
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }
        else
        {
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("[" + dateTime.ToString() + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            //loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            //loglineStringBuilder.Append(" [" + status + "]" + "\t");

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

public class ActionLogNew
{

    public string LogDirectory = "";
    //public int PageCount_COMMON = 1;
    //public static int PageCount_Service = 1;
    //public static int PageCount = 0;



    public bool Log(string Ip_Address, Enum value, string process, string status, string FolderName)
    {
        bool Status = false;
        string TypeSplit1 = string.Empty;
        string TypeSplit2 = string.Empty;
        //string Log_Directory = Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath) + "\\EventLog\\" + FolderName + "\\" + LogFileName_D(DateTime.Now) + "\\";

        string Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + LogFileName(DateTime.Now) + "\\";


        if (FolderName.IndexOf("SMSLOG") != -1)
        {
            // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\SMSLOG\\";
            Log_Directory = Log_Directory + "SMSLOG\\";
            TypeSplit2 = FolderName;
        }
        else if (FolderName.IndexOf("Type") != -1)
        {
            TypeSplit1 = FolderName.Split('_')[0];
            TypeSplit2 = FolderName.Split('_')[1];
            // Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\"+TypeSplit1.ToString()+"\\";
            Log_Directory = Log_Directory + TypeSplit1.ToString() + "\\";
        }
        else if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
        {
            Log_Directory = "C:\\inetpub\\wwwroot \\versatile_log\\EventLog\\" + FolderName + "\\";
        }
        else
        {
            TypeSplit2 = FolderName;
        }


        string action = GetEnumDescription(value);
        string logLine = BuildEventLogLine(Ip_Address, action, process, status, FolderName);
        LogDirectory = Log_Directory + LogFileName(DateTime.Now);
        if (CheckCreateLogDirectory(Log_Directory))
        {

            string baseFileName = LogDirectory;// "file";
            string fileExtension = ".txt";
            int maxSize = 1024; // Max size in bytes

            // Check the size of the current file
            string currentFileName = baseFileName + fileExtension;
            FileInfo fileInfo = new FileInfo(currentFileName);
            long fileSize = fileInfo.Length;

            // Check if the file size exceeds the maximum size
            if (fileSize > maxSize)
            {
                // Increment the file name
                int fileIndex = 1;
                string newFileName = $"{baseFileName}_{fileIndex}{fileExtension}";

                // Find a new file name that doesn't exist yet
                while (File.Exists(newFileName))
                {
                    fileIndex++;
                    newFileName = $"{baseFileName}_{fileIndex}{fileExtension}";
                }

                // Rename the file
                File.Move(currentFileName, newFileName);

                // Optionally, you can continue writing to the new file here
                // For demonstration purposes, let's just print the new file name
                Console.WriteLine($"File name incremented: {newFileName}");
            }
          
            try
            {
                //1Mb = 1048576;
                if (File.Exists(LogDirectory))
                {
                    int PageCount = 1;
                    bool WhileLoopCLose = true;
                    while (WhileLoopCLose)
                    {
                        LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
                        FileInfo fi = new FileInfo(LogDirectory);
                        var size = fi.Length;
                        if (size > 5242880)
                        {
                                PageCount++;
                                LogDirectory = (Log_Directory + LogFileName(DateTime.Now) + "_" + PageCount + ".txt");
                        }
                        else
                        {
                            LogDirectory = (Log_Directory + "\\" + "_" + PageCount + ".txt");
                            WhileLoopCLose = false;
                        }
                    }
                }
            }
            catch (Exception ec1)
            {
                //ErrorLog.Log_Exception(ec1, ec1.Message);
            }


            lock (typeof(ActionLog))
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

    private bool CheckCreateLogDirectory(string LogPath)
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

    private string BuildEventLogLine(string Ip_Address, string actionName, string process, string status, string FolderName)
    {
        DateTimeOffset dateTime = DateTime.Now;

        StringBuilder loglineStringBuilder = new StringBuilder();

        if (FolderName == "COMMON" || FolderName == "SERVICE" || FolderName == "SMS" || FolderName == "SMSDEBUG")
        {
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("[" + dateTime.ToString("dd.MM.yyyy HH:mm:ss ") + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }
        else if (FolderName.IndexOf("SMSLOG") != -1)
        {
            loglineStringBuilder.Append("[" + dateTime.ToString("dd.MM.yyyy HH:mm:ss ") + "]" + "\t");
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append(" [" + status + "]" + "\t");
            loglineStringBuilder.Append("\n");
        }
        else
        {
            loglineStringBuilder.Append(" [" + process + "]" + "\t");
            loglineStringBuilder.Append("[" + dateTime.ToString() + "]" + "\t");
            loglineStringBuilder.Append(" [" + Ip_Address + "]" + "\t");
            //loglineStringBuilder.Append(" [" + actionName + "]" + "\t");
            //loglineStringBuilder.Append(" [" + status + "]" + "\t");

            loglineStringBuilder.Append("\n");
        }

        return loglineStringBuilder.ToString();
    }

    private string LogFileName(DateTime CurrentDate)
    {
        return CurrentDate.ToString("dd_MM_yyyy");
    }
    public string GetEnumDescription(Enum value)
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

