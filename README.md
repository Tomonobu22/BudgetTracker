# Budget Tracker
## Active Development

ASP.NET Core MVC · .NET 10 · Entity Framework Core · SQL Server · ASP.NET Core Identity · Hangfire · MonsterASP.NET

## Overview
A full-stack personal finance application for managing and visualizing income, expenses, and investments. The application provides secure authentication, financial reporting, and a structured, maintainable architecture.

## Features
- **Financial Management:** Manage income, expenses, and investments.
- **Financial Reporting:** Visualize and track personal financial activity.
- **Secure Authentication:** User authentication and authorization using ASP.NET Core Identity.
- **Financial Data Import:** Import financial records through background processing.
- **Background Processing:** Asynchronous import jobs managed by Hangfire.

## Architecture & Technical Implementation
- Layered architecture with separation of concerns between presentation, business logic, and data access.
- Relational database modeling and code-first database migrations using Entity Framework Core.
- Authentication and authorization using ASP.NET Core Identity.
- Background job processing using Hangfire with persistent SQL Server storage.
- Local file storage for uploaded financial import files.
- Automated testing with dedicated Core and Web test projects.
- Production deployment on MonsterASP.NET with environment-specific configuration and secure secrets management.

## Technology Stack

| Category | Technology |
|---|---|
| Framework | ASP.NET Core MVC |
| Runtime | .NET 10 |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Authentication | ASP.NET Core Identity |
| Background Jobs | Hangfire |
| File Storage | Local File System |
| Hosting | MonsterASP.NET |
| Testing | Core and Web test projects |

## Documentation
For details about the infrastructure migration and application architecture, see:
- Architecture Overview

## Development Status
This project is under active development. Features and architecture may evolve as development progresses.