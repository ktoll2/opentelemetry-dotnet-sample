PROJECT := src/OrdersApi
PORT    ?= 5248
URL     := http://localhost:$(PORT)/orders
COUNT   ?= 50

# Set COLLECTOR=1 to include the optional Collector (see the README).
ifdef COLLECTOR
COMPOSE_PROFILE := --profile collector
ENDPOINT        := OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:14317
endif

.DEFAULT_GOAL := help
.PHONY: help up down run send

help: ## List the available targets
	@grep -E '^[a-z-]+:.*## ' $(MAKEFILE_LIST) | awk -F':.*## ' '{printf "  %-6s %s\n", $$1, $$2}'

up: ## Start the Aspire Dashboard (http://localhost:18888). COLLECTOR=1 also starts the Collector
	docker compose $(COMPOSE_PROFILE) up -d

down: ## Stop the dashboard and the Collector
	docker compose --profile collector down

run: ## Run the app. COLLECTOR=1 sends to the Collector instead of the dashboard
	$(ENDPOINT) ASPNETCORE_URLS=http://localhost:$(PORT) OTEL_METRIC_EXPORT_INTERVAL=1000 dotnet run --project $(PROJECT)

send: ## Send COUNT (default 50) mixed orders, some failing
	@for i in $$(seq 1 $(COUNT)); do \
		if [ $$((i % 3)) -eq 0 ]; then channel=mobile; else channel=web; fi; \
		if [ $$((i % 10)) -eq 0 ]; then items='[]'; \
		else items="[{\"sku\":\"A\",\"quantity\":2,\"unitPrice\":$$((i % 50 + 5))}]"; fi; \
		curl -s -o /dev/null -X POST $(URL) -H 'Content-Type: application/json' \
			-d "{\"accountId\":\"acct-$$i\",\"channel\":\"$$channel\",\"items\":$$items}"; \
	done; echo "sent $(COUNT) orders to $(URL)"
