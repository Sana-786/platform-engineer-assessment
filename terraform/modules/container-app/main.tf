resource "azurerm_container_app" "app" {
  name                         = var.name
  resource_group_name          = var.resource_group_name
  container_app_environment_id = var.environment_id

  revision_mode = "Single"

  identity {
    type         = "UserAssigned"
    identity_ids = [var.identity_id]
  }

  registry {
    server   = var.acr_login_server
    identity = var.identity_id
  }

  ingress {
    external_enabled = true
    target_port      = 8080

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {

    min_replicas = 1
    max_replicas = 5

    container {
      name   = "api"
      image  = var.image
      cpu    = 0.5
      memory = "1Gi"

      env {
        name  = "AZURE_CLIENT_ID"
        value = var.user_assigned_identity_client_id
      }

      # Azure App Configuration endpoint
      env {
        name  = "AppConfiguration__Endpoint"
        value = var.appconfig_endpoint
      }

      # Liveness Probe
      liveness_probe {
        transport = "HTTP"
        port      = 8080
        path      = "/health/live"

        interval_seconds        = 10
        timeout                 = 5
        failure_count_threshold = 3
      }

      # Readiness Probe
      readiness_probe {
        transport = "HTTP"
        port      = 8080
        path      = "/health/ready"

        interval_seconds        = 10
        timeout                 = 5
        failure_count_threshold = 3
      }
    }
  }
}