FROM golang:1.26.4-alpine AS go-source
WORKDIR /src/server
COPY server/go.mod server/go.sum ./
RUN go mod download
COPY server/ ./
ENV CGO_ENABLED=0

FROM go-source AS build-api
RUN go build -trimpath -o /out/api ./cmd/api

FROM scratch AS api
COPY --from=build-api /etc/ssl/certs/ca-certificates.crt /etc/ssl/certs/
COPY --from=build-api /out/api /api
USER 10001:10001
EXPOSE 8080
ENTRYPOINT ["/api"]

FROM go-source AS build-worker
RUN go build -trimpath -o /out/weekly ./cmd/weekly

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-generator
WORKDIR /src
COPY generator/Directory.Build.props generator/Generator.csproj generator/Starfall.Core.csproj generator/Program.cs generator/
COPY Assets/Race/Core/*.cs Assets/Race/Core/
RUN case "$(uname -m)" in x86_64) arch=x64 ;; aarch64) arch=arm64 ;; *) exit 2 ;; esac && \
    dotnet publish generator/Generator.csproj -c Release -r linux-$arch --self-contained -o /out

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS weekly
WORKDIR /app
COPY --from=build-worker /out/weekly ./
COPY --from=build-generator /out/ ./generator/
COPY Assets/Resources/Catalog.json shared/map.schema.json ./
USER app
ENTRYPOINT ["/app/weekly"]
