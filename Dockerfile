# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (better layer caching)
COPY src/AftabFashionStore/AftabFashionStore.csproj src/AftabFashionStore/
RUN dotnet restore src/AftabFashionStore/AftabFashionStore.csproj

# Copy the rest and publish
COPY src/AftabFashionStore/ src/AftabFashionStore/
RUN dotnet publish src/AftabFashionStore/AftabFashionStore.csproj \
    -c Release -o /app/publish --no-restore

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Run as the built-in non-root user; uploads folder must be writable.
RUN mkdir -p /app/wwwroot/uploads/products && chown -R $APP_UID /app/wwwroot/uploads
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "AftabFashionStore.dll"]
