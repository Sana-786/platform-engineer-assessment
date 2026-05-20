#Cloud-Native Platform Engineering Assessment

#Overview

This project demonstrates a cloud-native platform engineering solution built on Microsoft Azure using modern DevOps, SRE, Infrastructure as Code (IaC), and observability practices.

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
Method	       Endpoint	            Purpose
GET	           /health/live	        Liveness probe
GET	           /health/ready	      Readiness probe
GET	           /api/work	          Retrieve work items
POST	         /api/work	          Enqueue work item

#Base URL: https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io

#Infrastructure (Terraform)
terraform/
├── backend/
├── environments/
│   └── dev/
└── modules/
    ├── acr/
    ├── appconfig/
    ├── container-app/
    ├── container-app-env/
    ├── identity/
    ├── keyvault/
    ├── monitoring/
    ├── rbac/
    ├── resource-group/
    └── servicebus/

#CI/CD Pipelines

Infrastructure Pipeline (pipelines/infra-pipeline.yml)

Code Push → Terraform Init → Validate → Plan → Apply → Infrastructure Provisioned

Application Pipeline (pipelines/app-pipeline.yml)

Code Push → Build .NET → Build Docker → Push to ACR → Deploy to Container Apps

Autoscaling (KEDA)
Min replicas: 1
Max replicas: 5
Queue threshold: 5 messages
Cooldown: 300 seconds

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

#Health Checks
Endpoint	                          Purpose
/health/live	                      Process alive check (restart signal)
/health/ready	                      Dependency validation (traffic gate)

#Quick Start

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
curl https://https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/live
curl https://https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/health/ready

# Enqueue work
curl -X POST https://https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work \
  -H "Content-Type: application/json" \
  -d '{"payload":"sample-task"}'

# Get work items
curl https://https://aca-dotnet-api-dev.wittyfield-aac85782.centralindia.azurecontainerapps.io/api/work


