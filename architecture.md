# Architecture Overview


## 1. Infrastructure Migration
The application was migrated from Microsoft Azure to MonsterASP.NET following the expiration of the Azure Student subscription.

As part of this migration, the file storage and background processing infrastructure was redesigned to reduce external dependencies and simplify deployment.

## 2. Previous Architecture (Azure)
The application previously relied on:

- **Azure Blob Storage:** File storage for financial data imports.
- **Azure Queue Storage:** Queue management for background processing.
- **Background Worker:** Retrieved queued messages and processed uploaded files.

## 3. Current Architecture (MonsterASP.NET)
The application now uses:

- **Local File Storage:** Uploaded files are stored in the hosting environment's file system.
- **Hangfire:** Manages and executes background jobs, replacing Azure Queue Storage.
- **SQL Server:** Stores application data and persistent Hangfire job information.
- **ASP.NET Core:** Hosts the application and Hangfire background processing server.

## 4. Financial Data Import Workflow
The application supports importing the following financial data:

- Expenses
- Incomes
- Investments

The general import workflow is:

1. The user uploads a financial data file.
2. The application stores the file in the hosting environment.
3. IBackgroundJobClient.Enqueue() schedules a background job.
4. Hangfire persists the job information in SQL Server.
5. A Hangfire Server retrieves and executes the job.
6. The corresponding import service validates and processes the file.
7. Valid records are saved to the application database.
8. The job execution status is updated by Hangfire.

## 5. Background Job Management
Hangfire provides the following capabilities:

- Asynchronous background job execution.
- Persistent job storage.
- Automatic retries for failed jobs.
- Job status tracking.
- Background job monitoring through the Hangfire Dashboard.

## 6. Technical Considerations
- Uploaded files must remain accessible until processing is completed.
- Hangfire requires persistent storage to preserve job information.
- The Hangfire Server must remain active to execute pending jobs.
- Import operations should handle validation errors and prevent duplicate records.
- Temporary files should be cleaned up according to the application's retention policy.

## 7. Migration Benefits
- Reduced dependency on Microsoft Azure services.
- Simplified infrastructure and deployment.
- Centralized background job management.
- Reduced infrastructure costs.


## 8. Summary of Technologies
- **Hosting Provider:** MonsterASP.NET
- **Application Framework:** ASP.NET Core
- **Background Processing:** Hangfire
- **Database:** SQL Server
- **File Storage:** Local File System