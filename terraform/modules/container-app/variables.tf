variable "name" {
  type = string
}

variable "location" {
  type = string
}

variable "resource_group_name" {
  type = string
}

variable "environment_id" {
  type = string
}

variable "image" {
  type = string
}

variable "acr_login_server" {
  type = string
}

variable "acr_id" {
  type = string
}

variable "identity_id" {
  type = string
}

variable "identity_principal" {
  type = string
}

variable "appconfig_endpoint" {
  type = string
}

variable "user_assigned_identity_client_id" {
  type = string
}

# =========================
# Service Bus Scaling
# =========================

variable "servicebus_queue_name" {
  type = string
}

variable "servicebus_namespace" {
  type = string
}

variable "servicebus_connection_string" {
  type      = string
  sensitive = true
}