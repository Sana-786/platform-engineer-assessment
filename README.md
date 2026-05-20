#Cloud-Native Platform Engineering Assessment

#Overview
This solution follows an event-driven cloud-native architecture built on Microsoft Azure.
The ASP.NET Core API receives requests and asynchronously publishes messages to Azure Service Bus. A background worker service independently consumes and processes the messages.
The application is containerized using Docker and deployed to Azure Container Apps for simplified container orchestration, autoscaling, and revision-based deployments.
Infrastructure is provisioned using Terraform modules to ensure reproducibility and environment consistency.
Azure Application Insights provides centralized observability including logs, metrics, traces, and exception monitoring.
Azure App Configuration and Azure Key Vault are integrated for centralized configuration and secure secret management.
Managed Identity is used for secure Azure authentication without storing credentials in code or pipelines.

#Features

- ASP.NET Core Web API with Azure Service Bus messaging
- Background worker processing with queue-based autoscaling (KEDA)
- Azure Container Apps deployment with revision-based strategy
- Terraform Infrastructure as Code (modular structure)
- Azure Application Insights observability
- Azure App Configuration & Key Vault integration
- Managed Identity authentication
- Azure DevOps CI/CD pipelines
- Health monitoring and resiliency mechanisms


#Architecture

![WorkApi Architecture](./architecture.jpg)


#Technology Stack
Component	               Technology
API Framework	           ASP.NET Core
Messaging	               Azure Service Bus
Containerization	       Docker
Container Platform	     Azure Container Apps
IaC	                     Terraform
CI/CD	                   Azure DevOps
Registry	               Azure Container Registry
Monitoring	             Application Insights
Secrets	                 Azure Key Vault
Configuration	           Azure App Configuration

#API Endpoints
Method	        Endpoint	            Purpose
GET	             /health/live	      Liveness probe
GET	             /health/ready	      Readiness probe
GET	             /api/work	            Retrieve work items
POST	             /api/work	            Enqueue work item


**Note:**  
> Accessing the base URL directly will return a blank response because no default route (`/`) is configured in the application.  
> Please use the API and health-check endpoints listed below.

**Base URL:** 
> https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io

#Application Workflow

#POST /api/work Flow

Receive Request
      ↓
Validate Payload
      ↓
Store Work Item
      ↓
Publish Message to Service Bus
      ↓
Return HTTP 202 Accepted

#Background Worker Flow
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

#Infrastructure (Terraform)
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

#Provisioned Azure Resources
Resource Group
Azure Container Registry
Azure Container Apps Environment
Azure Container App
Azure Service Bus Namespace
Azure Service Bus Queue
Azure Application Insights
Azure Monitor
Azure Key Vault
Azure App Configuration
Managed Identity      
 
#CI/CD Pipelines 
Two separate Azure DevOps pipelines are implemented.

#Terraform Backend
Remote Terraform state is stored in Azure Storage Account.

#Infrastructure Pipeline 
Pipeline File:pipelines/infra-pipeline.yml

Code Push → Terraform Init → Validate → Plan → Apply → Infrastructure Provisioned

#Application Deployment Pipeline
Pipeline File: pipelines/app-pipeline.yml

Code Push → Build .NET → Build Docker → Push to ACR → Deploy to Container Apps

#Revision-Based Deployment
Azure Container Apps revision-based deployment strategy is implemented using:
--revision-suffix $(Build.BuildId)

#Queue-Based Autoscaling (KEDA)
Queue-based autoscaling is implemented using Azure Container Apps with KEDA Service Bus triggers.
#Scaling Configuration
Autoscaling (KEDA)
Min replicas: 1
Max replicas: 5
Queue threshold: 5 messages
Cooldown: 300 seconds

#Scaling Flow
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

#Scaling Verification Commands
Check Current Replicas

az containerapp replica list \
  --name aca-dotnet-api-dev \
  --resource-group rg-dotnet-dev \
  --output table

#Generate Queue Load

for i in {1..100}
do
  curl -X POST \
    "https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work" \
    -H "Content-Type: application/json" \
    -d "{\"payload\":\"load-test-$i\"}"

  echo ""
done

#Check Queue Backlog
az servicebus queue show \
  --resource-group rg-dotnet-dev \
  --namespace-name sb-dotnet-dev \
  --name workqueue \
  --query countDetails

#Retry & Dead-Letter Handling
Azure Service Bus retry and dead-letter handling is implemented for resiliency.
#Features
Automatic retry handling
Delivery count tracking
Dead-letter queue support
Failure isolation
Message durability
#Benefits:
Prevents message loss
Improves reliability
Supports operational troubleshooting  

#Security
Managed Identity for Azure authentication (no hardcoded credentials)
Key Vault for secrets (connection strings, sensitive config)
App Configuration for centralized settings

#Observability
Structured logging
Request/dependency monitoring
Exception tracking
Distributed tracing
Custom metrics
![Dashboard](./dashboard.png)

#Health Checks
Endpoint	                            Purpose
/health/live	                      Process alive check (restart signal)
/health/ready	                      Dependency validation (traffic gate)

#Deployment Steps

# Clone
git clone <repository-url>
cd testpoc

# Run locally
dotnet run --project WebApplication1

# Docker build
docker build -f docker/Dockerfile -t webapplication1 .

# Terraform deploy
cd terraform/environments/dev
terraform init && terraform apply

Testing

# Health checks
curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/live
curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/ready

# Enqueue work
curl -X POST \
  "https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work" \
  -H "Content-Type: application/json" \
  -d '{"payload":"sample-task"}'

# Get work items
curl curl https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work