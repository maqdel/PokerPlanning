export const apiBaseUrl =
  import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? '';

export async function getHealth() {
  const response = await fetch(`${apiBaseUrl}/api/health`);
  if (!response.ok) {
    throw new Error(`Health check failed with status ${response.status}`);
  }
  return response.json() as Promise<{ status: string; service: string }>;
}

export interface ParticipantPublicDto {
  participantId: string
  name: string
  isAdmin: boolean
  isConnected: boolean
  hasVoted: boolean
  selectedCard: number | null
}

export interface SessionPublicDto {
  sessionId: string
  status: string
  roundStatus: string
  roundNumber: number
  participants: ParticipantPublicDto[]
  average: string | null
}

export interface CreateSessionResponse {
  session: SessionPublicDto
  participantId: string
  participantCredential: string
  adminSecret: string
}

export interface JoinSessionResponse {
  session: SessionPublicDto
  participantId: string
  participantCredential: string
}

async function readError(response: Response) {
  const body = await response.json().catch(() => null) as { error?: string } | null
  throw new Error(body?.error ?? `Request failed with status ${response.status}`)
}

export async function createSession(name: string) {
  const response = await fetch(`${apiBaseUrl}/api/sessions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name }),
  })
  if (!response.ok) await readError(response)
  return response.json() as Promise<CreateSessionResponse>
}

export async function joinSession(sessionId: string, name: string) {
  const response = await fetch(`${apiBaseUrl}/api/sessions/${encodeURIComponent(sessionId)}/join`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name }),
  })
  if (!response.ok) await readError(response)
  return response.json() as Promise<JoinSessionResponse>
}

export async function getSession(sessionId: string) {
  const response = await fetch(`${apiBaseUrl}/api/sessions/${encodeURIComponent(sessionId)}`)
  if (!response.ok) await readError(response)
  return response.json() as Promise<SessionPublicDto>
}
