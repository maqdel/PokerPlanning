import * as signalR from '@microsoft/signalr';

const apiBaseUrl =
  import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? '';

export function createSessionConnection() {
  return new signalR.HubConnectionBuilder()
    .withUrl(`${apiBaseUrl}/hubs/session`)
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Information)
    .build();
}
