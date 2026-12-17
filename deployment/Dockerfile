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

FROM node:24-alpine AS weekly
WORKDIR /app
COPY --from=build-worker /out/weekly ./
COPY generator/generate.mjs generator/
COPY three/package.json three/
COPY three/game/dungeon.js three/game/
COPY shared/catalog.json shared/map.schema.json shared/
USER node
ENTRYPOINT ["/app/weekly"]
