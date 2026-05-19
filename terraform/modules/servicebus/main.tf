resource "azurerm_servicebus_namespace" "sb" {
  name                = var.namespace_name
  location            = var.location
  resource_group_name = var.resource_group_name

  sku = "Standard"

  local_auth_enabled = true
}

resource "azurerm_servicebus_queue" "queue" {
  name         = var.queue_name
  namespace_id = azurerm_servicebus_namespace.sb.id

  # Retry handling
  max_delivery_count = 3

  # Message TTL
  default_message_ttl = "P14D"

  # Dead-lettering
  dead_lettering_on_message_expiration = true

  # Duplicate detection
  requires_duplicate_detection = false

  # Lock duration
  lock_duration = "PT1M"

  # Partitioning
  partitioning_enabled = true
}