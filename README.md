# Cloud-Native Platform Engineering Assessment

# Overview

This project demonstrates a cloud-native platform engineering solution built on Microsoft Azure using modern DevOps, SRE, Infrastructure as Code (IaC), and observability practices.

The solution implements:

* ASP.NET Core Web API
* Azure Service Bus asynchronous messaging
* Background worker processing
* Azure Container Apps deployment
* Terraform Infrastructure as Code
* Azure Application Insights observability
* Azure App Configuration centralized configuration
* Azure Key Vault secret management
* Managed Identity authentication
* Azure DevOps CI/CD pipelines
* Queue-based autoscaling using KEDA
* Health monitoring and resiliency mechanisms

The implementation follows cloud-native and platform engineering principles focused on:

* Scalability
* Reliability
* Security
* Observability
* Automation
* Maintainability

---

# Architecture Overview

## High-Level Architecture Layout

Use this layout in draw.io with official Azure icons.

```text
                    ┌────────────────────┐
                    │ Client / Postman   │
                    └─────────┬──────────┘
                              │
                              ▼
                 ┌─────────────────────────┐
                 │ Azure Container Apps    │
                 │ ASP.NET Core API        │
                 └─────────┬───────────────┘
                           │
                           │ Queue Message
                           ▼
                 ┌─────────────────────────┐
                 │ Azure Service Bus       │
                 │ Queue                   │
                 └─────────┬───────────────┘
                           │
                           ▼
                 ┌─────────────────────────┐
                 │ Background Worker       │
                 │ Hosted Service          │
                 └─────────┬───────────────┘
                           │
                           ▼
                 ┌─────────────────────────┐
                 │ In-Memory Work Store    │
                 └─────────────────────────┘


 ┌───────────────────────────────────────────────────────┐
 │ Observability & Security Layer                        │
 │                                                       │
 │  • Azure Application Insights                         │
 │  • Azure Monitor                                      │
 │  • Azure Key Vault                                    │
 │  • Azure App Configuration                            │
 │  • Managed Identity                                   │
 └───────────────────────────────────────────────────────┘


 ┌───────────────────────────────────────────────────────┐
 │ CI/CD                                                 │
 │                                                       │
 │ Azure DevOps Pipelines                                │
 │  • Infra Pipeline (Terraform)                         │
 │  • App Pipeline (Build + Docker + Deploy)             │
 └───────────────────────────────────────────────────────┘


 ┌───────────────────────────────────────────────────────┐
 │ Azure Infrastructure                                  │
 │                                                       │
 │  • Azure Container Registry                           │
 │  • Container Apps Environment                         │
 │  • Service Bus                                        │
 │  • Application Insights                               │
 │  • Key Vault                                          │
 │  • App Configuration                                  │
 └───────────────────────────────────────────────────────┘
```

---

# Solution Architecture

This solution follows an event-driven cloud-native architecture built on Microsoft Azure.

The ASP.NET Core API receives requests and asynchronously publishes messages to Azure Service Bus. A background worker service independently consumes and processes the messages.

The application is containerized using Docker and deployed to Azure Container Apps for simplified container orchestration, autoscaling, and revision-based deployments.

Infrastructure is provisioned using Terraform modules to ensure reproducibility and environment consistency.

Azure Application Insights provides centralized observability including logs, metrics, traces, and exception monitoring.

Azure App Configuration and Azure Key Vault are integrated for centralized configuration and secure secret management.

Managed Identity is used for secure Azure authentication without storing credentials in code or pipelines.

---

# Features Implemented

* Containerized ASP.NET Core Web API
* Azure Service Bus queue integration
* Background worker processing
* Azure Container Apps deployment
* Terraform Infrastructure as Code
* Azure DevOps CI/CD pipelines
* Azure Container Registry integration
* Managed Identity authentication
* Azure Key Vault integration
* Azure App Configuration integration
* Azure Application Insights monitoring
* Health probes (liveness/readiness)
* Queue-based autoscaling using KEDA
* Revision-based deployment strategy
* Retry handling and dead-letter support
* Structured logging and telemetry

---

# Technology Stack

| Component          | Technology                 |
| ------------------ | -------------------------- |
| API Framework      | ASP.NET Core               |
| Messaging          | Azure Service Bus          |
| Containerization   | Docker                     |
| Container Platform | Azure Container Apps       |
| IaC                | Terraform                  |
| CI/CD              | Azure DevOps               |
| Registry           | Azure Container Registry   |
| Monitoring         | Azure Application Insights |
| Secrets Management | Azure Key Vault            |
| Configuration      | Azure App Configuration    |

---

# Azure Services Used

* Azure Container Apps
* Azure Container Apps Environment
* Azure Service Bus
* Azure Container Registry
* Azure Application Insights
* Azure Monitor
* Azure Key Vault
* Azure App Configuration
* Managed Identity

---

# API Endpoints

| Method | Endpoint      | Purpose                       |
| ------ | ------------- | ----------------------------- |
| GET    | /health/live  | Liveness probe                |
| GET    | /health/ready | Readiness probe               |
| GET    | /api/work     | Retrieve processed work items |
| POST   | /api/work     | Enqueue work item             |

---

# Application Workflow

## POST /api/work Flow

```text
Receive Request
      ↓
Validate Payload
      ↓
Store Work Item
      ↓
Publish Message to Service Bus
      ↓
Return HTTP 202 Accepted
```

## Background Worker Flow

```text
Receive Message
      ↓
Deserialize Payload
      ↓
Update Status = Processing
      ↓
Execute Business Logic
      ↓
Success → Complete Message
Failure → Retry / Dead-Letter
```

---

# Infrastructure as Code

Terraform is used for provisioning all Azure infrastructure resources.

## Terraform Module Structure

```text
terraform/
 ├── backend
 ├── environments
 │    └── dev
 └── modules
      ├── acr
      ├── appconfig
      ├── container-app
      ├── container-app-env
      ├── identity
      ├── keyvault
      ├── monitoring
      ├── rbac
      ├── resource-group
      └── servicebus
```

## Provisioned Azure Resources

* Resource Group
* Azure Container Registry
* Azure Container Apps Environment
* Azure Container App
* Azure Service Bus Namespace
* Azure Service Bus Queue
* Azure Application Insights
* Azure Monitor
* Azure Key Vault
* Azure App Configuration
* Managed Identity

---

# CI/CD Pipelines

Two separate Azure DevOps pipelines are implemented.

## 1. Infrastructure Pipeline

Pipeline File:

```text
pipelines/infra-pipeline.yml
```

### Responsibilities

* Terraform init
* Terraform validate
* Terraform plan
* Terraform apply
* Provision Azure infrastructure
* Manage Terraform remote backend state

### Terraform Backend

Remote Terraform state is stored in Azure Storage Account.

### Pipeline Flow

```text
Code Push
    ↓
Terraform Init
    ↓
Terraform Validate
    ↓
Terraform Plan
    ↓
Terraform Apply
    ↓
Azure Infrastructure Provisioned
```

---

## 2. Application Deployment Pipeline

Pipeline File:

```text
pipelines/app-pipeline.yml
```

### Responsibilities

* Restore .NET dependencies
* Build application
* Build Docker image
* Push image to Azure Container Registry
* Deploy to Azure Container Apps
* Create new ACA revision

### Pipeline Flow

```text
Code Push
    ↓
Build .NET Application
    ↓
Build Docker Image
    ↓
Push Image to ACR
    ↓
Deploy to Azure Container Apps
    ↓
Create New Revision
```

---

# Revision-Based Deployment

Azure Container Apps revision-based deployment strategy is implemented using:

```bash
--revision-suffix $(Build.BuildId)
```

Benefits:

* Zero-downtime deployment
* Easy rollback capability
* Deployment traceability
* Safer production releases

---

# Security Implementation

The solution follows security best practices.

## Managed Identity

Managed Identity is used with DefaultAzureCredential for secure Azure authentication.

Benefits:

* No hardcoded credentials
* No secrets in source code
* No secrets in pipeline YAML
* Secure Azure AD authentication

## Azure Key Vault

Azure Key Vault is integrated for secure secret management.

Examples:

* Connection strings
* Sensitive configuration values
* Application secrets

## Azure App Configuration

Azure App Configuration is used for centralized configuration management.

Examples:

* Queue names
* Environment variables
* Application settings

---

# Observability & Monitoring

Azure Application Insights is integrated for observability.

## Telemetry Implemented

* Structured logging
* Request monitoring
* Dependency monitoring
* Exception tracking
* Distributed tracing
* Custom metrics
* Retry telemetry
* Processing telemetry

## Monitoring Features

* Application logs
* Failure tracking
* Queue processing visibility
* Health monitoring
* Performance monitoring

---

# Health Checks

## Liveness Probe

Endpoint:

```text
/health/live
```

Purpose:

* Checks if application process is alive
* Used by Azure Container Apps for restart decisions

---

## Readiness Probe

Endpoint:

```text
/health/ready
```

Purpose:

* Validates application dependencies
* Checks Service Bus connectivity
* Ensures application is ready to receive traffic

---

# Queue-Based Autoscaling (KEDA)

Queue-based autoscaling is implemented using Azure Container Apps with KEDA Service Bus triggers.

## Scaling Configuration

* Minimum replicas: 1
* Maximum replicas: 5
* Queue trigger threshold: 5 messages
* Polling interval: 30 seconds
* Cooldown period: 300 seconds

## Scaling Flow

```text
Queue Backlog Increases
        ↓
KEDA Detects Pending Messages
        ↓
Azure Container Apps Scales Out
        ↓
Additional Replicas Created
        ↓
Queue Processing Completes
        ↓
Cooldown Period Starts
        ↓
Scale Back to Minimum Replicas
```

## Scaling Verification Commands

### Check Current Replicas

```bash
az containerapp replica list \
  --name aca-dotnet-api-dev \
  --resource-group rg-dotnet-dev \
  --output table
```

### Generate Queue Load

```bash
for i in {1..100}
do
  curl -X POST \
    https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work \
    -H "Content-Type: application/json" \
    -d "{\"payload\":\"load-test-$i\"}"
done
```

### Check Queue Backlog

```bash
az servicebus queue show \
  --resource-group rg-dotnet-dev \
  --namespace-name sb-dotnet-dev \
  --name workqueue \
  --query countDetails
```

---

# Retry & Dead-Letter Handling

Azure Service Bus retry and dead-letter handling is implemented for resiliency.

## Features

* Automatic retry handling
* Delivery count tracking
* Dead-letter queue support
* Failure isolation
* Message durability

Benefits:

* Prevents message loss
* Improves reliability
* Supports operational troubleshooting

---

# Deployment Steps

## Prerequisites

* Azure Subscription
* Azure CLI
* Terraform
* Docker
* .NET SDK
* Azure DevOps

---

# Local Development Setup

## Clone Repository

```bash
git clone <repository-url>
cd testpoc
```

## Run Application Locally

```bash
dotnet run --project WebApplication1
```

---

# Docker Build

## Build Docker Image

```bash
docker build -f docker/Dockerfile -t webapplication1 .
```

## Push to Azure Container Registry

```bash
az acr login --name <acr-name>

docker tag webapplication1 <acr-name>.azurecr.io/webapplication1:v1

docker push <acr-name>.azurecr.io/webapplication1:v1
```

---

# Terraform Deployment

## Initialize Terraform

```bash
terraform init
```

## Validate Terraform

```bash
terraform validate
```

## Terraform Plan

```bash
terraform plan
```

## Terraform Apply

```bash
terraform apply
```

---

# Testing APIs

## Public Endpoint

```text
https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io
```

---

## Liveness Probe

```bash
curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/live
```

## Readiness Probe

```bash
curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/ready
```

## Enqueue Work Item

```bash
curl -X POST \
  https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work \
  -H "Content-Type: application/json" \
  -d '{"payload":"sample-task"}'
```

## Retrieve Work Items

```bash
curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work
```

---

# Design Decisions

## Why Azure Container Apps?

Azure Container Apps provides:

* Managed container hosting
* Event-driven autoscaling
* Revision management
* Reduced operational complexity
* Built-in ingress
* Simplified deployment model

---

## Why Azure Service Bus?

Azure Service Bus enables:

* Asynchronous communication
* Loose coupling
* Retry capability
* Failure isolation
* Scalability
* Reliability

---

## Why Managed Identity?

Managed Identity removes the need for storing credentials in code and pipelines while providing secure Azure authentication.

---

## Why Terraform Modules?

Modular Terraform structure improves:

* Reusability
* Maintainability
* Environment consistency
* Separation of concerns

---

# Reliability Features

Implemented reliability mechanisms:

* Queue-based asynchronous processing
* Retry handling
* Dead-letter queue support
* Health probes
* Structured logging
* Dependency validation
* Distributed tracing
* Horizontal autoscaling

---

# Security Best Practices

Implemented security practices:

* Managed Identity authentication
* No secrets in source code
* No secrets in pipeline YAML
* Azure Key Vault integration
* Centralized configuration management
* Environment-based configuration

---

# Known Limitations

Current implementation uses:

* In-memory storage instead of persistent database
* Single environment deployment model
* Basic monitoring setup

---

# Future Improvements

Possible future enhancements:

* Cosmos DB integration
* OpenTelemetry implementation
* Azure Monitor Workbook dashboards
* Blue/green deployment strategy
* Canary rollout strategy
* Private networking
* Persistent storage layer
* Multi-environment deployment strategy

---

# Interview Talking Points

## Key Platform Engineering Concepts Demonstrated

* Cloud-native architecture
* Event-driven systems
* Infrastructure as Code
* CI/CD automation
* Secure secret management
* Managed Identity authentication
* Containerization
* Observability engineering
* Queue-based processing
* Health monitoring
* Distributed tracing
* Horizontal autoscaling
* Modular infrastructure design

---

# Public Endpoints

```text
GET  /health/live
GET  /health/ready
GET  /api/work
POST /api/work
```

Base URL:

```text
https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io
```

---

# Conclusion

This project demonstrates a production-oriented cloud-native platform engineering implementation on Microsoft Azure using modern DevOps, SRE, observability, Infrastructure as Code, and security best practices.

The solution showcases scalable event-driven architecture, automated infrastructure provisioning, CI/CD automation, queue-based autoscaling, secure secret management, and centralized observability while maintaining simplicity and operational efficiency through Azure Container Apps.
