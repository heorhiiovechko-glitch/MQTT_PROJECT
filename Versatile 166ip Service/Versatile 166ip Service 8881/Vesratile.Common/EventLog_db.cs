using System;
using System.Collections.Generic;

using System.Text;
using System.ComponentModel ;
using System.Reflection;

public enum EventLog_db
{
         

    [Description("01")]    LocalEndpoint,
    [Description("02")]   RemoteEndpoint,
    [Description("03")]       RemoteData,
    [Description("04")]   LoadInDatabase,
    
    [Description("05")]    ServiceError,
    [Description("06")]    SelectFromDatabase,
    [Description("07")]    License,
    [Description("08")]    EmailStatus,
    [Description("09")]
    DeviceData,
    [Description("10")]
    SMS,
       
}

public enum EventLog_dbType
{
    LocalEndpoint = 1,
    RemoteEndpoint = 2,
    RemoteData = 3,
    LoadInDatabase = 4,
    ServiceError = 5,
    SelectFromDatabase = 6,
    License = 7,
    EmailStatus = 8,
    DeviceData =9,
    SMS = 10,
    
}
