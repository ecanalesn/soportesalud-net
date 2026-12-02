# Imagen para el despliegue (Render). La base de datos va aparte: Oracle Autonomous Database.
#   docker build -t soportesalud-net .
#   docker run -p 8080:8080 -e "ConnectionStrings__Oracle=..." soportesalud-net

# --- Compilación ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY src/SoporteSalud.Web/SoporteSalud.Web.csproj src/SoporteSalud.Web/
RUN dotnet restore src/SoporteSalud.Web/SoporteSalud.Web.csproj
COPY src/ src/
RUN dotnet publish src/SoporteSalud.Web/SoporteSalud.Web.csproj -c Release -o /app --no-restore

# --- Ejecución ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Usuario sin privilegios que traen las imágenes de .NET
USER $APP_UID
# Render indica el puerto en la variable PORT; en local, 8080
ENV PORT=8080
EXPOSE 8080
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=$PORT exec dotnet SoporteSalud.Web.dll"]
