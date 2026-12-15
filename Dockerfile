FROM node:22-alpine AS frontend
WORKDIR /web
COPY src/agenda-web/package*.json ./
RUN npm ci
COPY src/agenda-web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /projeto
COPY src/Agenda.Api/Agenda.Api.csproj src/Agenda.Api/
RUN dotnet restore src/Agenda.Api/Agenda.Api.csproj
COPY src/Agenda.Api/ src/Agenda.Api/
COPY docs/suporte/ docs/suporte/
RUN dotnet publish src/Agenda.Api/Agenda.Api.csproj -c Release --no-restore -o /publicado

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /publicado ./
COPY --from=frontend /web/dist ./wwwroot/
COPY infra/supabase-ca.crt ./certificados/supabase-ca.crt
RUN mkdir /dados && chown app:app /dados
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Agenda.Api.dll"]
