# Poker Planning requirements

The product requirements are maintained in `.github/prompts/poker-planning.prompt.md`.

## Phase 1 scope

- React, TypeScript and Vite frontend
- Tailwind CSS and React Router
- ASP.NET Core Web API and SignalR backend
- GitHub Codespaces configuration
- Basic health and SignalR communication
- Placeholder routes for create and enter session

## Implemented requirements

- Seven-phase implementation from setup through responsive final verification.
- Six-digit sessions and case-insensitive duplicate-name validation.
- Private in-memory votes that are only revealed by the administrator.
- Server-calculated averages, excluding participants with no vote and mapped to the nearest available card value; exact ties round up.
- Secure participant and administrative credentials.
- SignalR session groups and reconnection state updates.
- Two-hour active-session inactivity expiration and 24-hour closed-code retention.
- Responsive, accessible create, join and session interfaces.

## MVP limitation

The backend uses one in-memory process. Restarting it removes active sessions and closed codes. The application should run as a single backend instance.
