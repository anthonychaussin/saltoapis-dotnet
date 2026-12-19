
SHELL = /bin/bash

REPORTS_DIR ?= .reports
ARTIFACTS_DIR ?= artifacts
CONFIGURATION ?= Release

# Overridable by CI
COMMIT_SHORT     ?= $(shell git rev-parse --verify --short HEAD)
VERSION_NOPREFIX ?= "0.0.0-sha.$(COMMIT_SHORT)"
VERSION          ?= "v$(VERSION_NOPREFIX)"
PACKAGE_VERSION  ?= $(VERSION_NOPREFIX)

.PHONY: prepare
prepare:
	dotnet tool restore
	dotnet restore saltoapis-dotnet.sln

.PHONY: sanity-check
sanity-check:

.PHONY: build
build:
	dotnet build saltoapis-dotnet.sln -c $(CONFIGURATION) --no-restore

.PHONY: test
test:
	dotnet test saltoapis-dotnet.sln -c $(CONFIGURATION) --no-build --filter "FullyQualifiedName!~IntegrationTests"

.PHONY: pack
pack:
	dotnet pack saltoapis-dotnet.sln -c $(CONFIGURATION) --no-build -o "$(ARTIFACTS_DIR)/nuget" /p:PackageVersion=$(PACKAGE_VERSION)

.PHONY: release
release: pack
	@if [ -n "$$NUGET_API_KEY" ]; then \
		pwsh ./scripts/Push-NuGetPackages.ps1 -ArtifactsDir "$(ARTIFACTS_DIR)/nuget" -ApiKey "$$NUGET_API_KEY"; \
	fi

.PHONY: clean
clean:
	dotnet clean saltoapis-dotnet.sln -c $(CONFIGURATION)
	rm -rf "$(ARTIFACTS_DIR)"