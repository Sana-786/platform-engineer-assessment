variable "name" {
  type = string
}

variable "resource_group_name" {
  type = string
}

variable "location" {
  type = string
}

variable "public_network_access" {
  type    = string
  default = "Enabled"
}

variable "servicebus_namespace" {
  type = string
}

variable "queue_name" {
  type = string
}

variable "sb_secret_uri" {
  type = string
}

variable "ai_secret_uri" {
  type = string
}