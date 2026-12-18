import { useEffect, useRef, useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { HubConnectionState, type HubConnection } from '@microsoft/signalr'
import { Eye, Hourglass, Users, Wifi, WifiOff } from 'lucide-react'
import { getSession, type CreateSessionResponse, type JoinSessionResponse, type SessionPublicDto } from '../services/api'
import { createSessionConnection } from '../services/sessionConnection'

export function SessionPage() {
  const { sessionId = '' } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const initialResponse = location.state as CreateSessionResponse | JoinSessionResponse | null
  const [session, setSession] = useState<SessionPublicDto | null>(initialResponse?.session ?? null)
  const [error, setError] = useState('')
  const [connectionState, setConnectionState] = useState('Connecting')
  const [ownCard, setOwnCard] = useState<number | null>(null)
  const [actionError, setActionError] = useState('')
  const [showEndConfirmation, setShowEndConfirmation] = useState(false)
  const connectionRef = useRef<HubConnection | null>(null)
  const participantId = sessionStorage.getItem(`poker:${sessionId}:participantId`)
  const participantCredential = sessionStorage.getItem(`poker:${sessionId}:participantCredential`)
  const adminSecret = sessionStorage.getItem(`poker:${sessionId}:adminSecret`)
  const isAdmin = session?.participants.some(
    participant => participant.participantId === participantId && participant.isAdmin) ?? false

  useEffect(() => {
    if (!showEndConfirmation) return
    function handleEscape(event: KeyboardEvent) {
      if (event.key === 'Escape') setShowEndConfirmation(false)
    }
    window.addEventListener('keydown', handleEscape)
    return () => window.removeEventListener('keydown', handleEscape)
  }, [showEndConfirmation])

  useEffect(() => {
    if (!sessionId) return
    let disposed = false
    const connection = createSessionConnection()
    connectionRef.current = connection

    connection.on('SessionStateUpdated', (updated: SessionPublicDto) => {
      if (!disposed) setSession(updated)
    })
    connection.on('ParticipantJoined', (updated: SessionPublicDto) => {
      if (!disposed) setSession(updated)
    })
    connection.on('ParticipantLeft', (updated: SessionPublicDto) => {
      if (!disposed) setSession(updated)
    })
    connection.on('VoteSubmitted', (updated: SessionPublicDto) => {
      if (!disposed) setSession(updated)
    })
    connection.on('HandRevealed', (updated: SessionPublicDto) => {
      if (!disposed) setSession(updated)
    })
    connection.on('NewHandStarted', (updated: SessionPublicDto) => {
      if (!disposed) {
        setSession(updated)
        setOwnCard(null)
      }
    })
    connection.on('SessionEnded', (ended: { sessionId: string; message: string }) => {
      if (!disposed) {
        setActionError(ended.message)
        window.setTimeout(() => navigate('/'), 1200)
      }
    })
    connection.onreconnecting(() => {
      if (!disposed) setConnectionState('Reconnecting')
    })
    connection.onreconnected(async () => {
      if (disposed) return
      setConnectionState('Connected')
      if (participantId && participantCredential) {
        await connection.invoke('JoinSessionGroup', sessionId, participantId, participantCredential)
      }
    })
    connection.onclose(() => {
      if (!disposed) setConnectionState('Disconnected')
    })

    async function connect() {
      try {
        const updated = await getSession(sessionId)
        if (!disposed) setSession(updated)
        await connection.start()
        if (!disposed) setConnectionState(connection.state === HubConnectionState.Connected ? 'Connected' : 'Connecting')
        if (participantId && participantCredential) {
          await connection.invoke('JoinSessionGroup', sessionId, participantId, participantCredential)
        }
      } catch (exception) {
        if (!disposed) setError(exception instanceof Error ? exception.message : 'Unable to connect to session')
      }
    }

    void connect()
    return () => {
      disposed = true
      void connection.stop()
      connectionRef.current = null
    }
  }, [navigate, participantCredential, participantId, sessionId])

  async function submitVote(card: number) {
    if (!participantId || !participantCredential || !connectionRef.current) return
    setActionError('')
    try {
      const ownState = await connectionRef.current.invoke('SubmitVote', sessionId, participantId, participantCredential, card)
      setOwnCard(ownState.selectedCard)
    } catch (exception) {
      setActionError(exception instanceof Error ? exception.message : 'Unable to submit vote')
    }
  }

  async function revealHand() {
    if (!adminSecret || !connectionRef.current) return
    setActionError('')
    try {
      await connectionRef.current.invoke('RevealHand', sessionId, adminSecret)
    } catch (exception) {
      setActionError(exception instanceof Error ? exception.message : 'Unable to reveal hand')
    }
  }

  async function startNewHand() {
    if (!adminSecret || !connectionRef.current) return
    setActionError('')
    try {
      await connectionRef.current.invoke('StartNewHand', sessionId, adminSecret)
    } catch (exception) {
      setActionError(exception instanceof Error ? exception.message : 'Unable to start new hand')
    }
  }

  async function endSession() {
    if (!adminSecret || !connectionRef.current) return
    setActionError('')
    setShowEndConfirmation(false)
    try {
      await connectionRef.current.invoke('EndSession', sessionId, adminSecret)
      navigate('/')
    } catch (exception) {
      setActionError(exception instanceof Error ? exception.message : 'Unable to end session')
    }
  }

  if (error) {
    return (
      <main className="page-enter flex min-h-screen items-center justify-center px-6">
        <section className="w-full max-w-md rounded-2xl border border-red-100 bg-white p-8 text-center shadow-lg">
          <p className="text-sm font-bold uppercase tracking-wide text-red-600">Unable to open session</p>
          <p className="mt-3 text-slate-700" role="alert">{error}</p>
          <button type="button" onClick={() => navigate('/join')} className="mt-6 rounded-xl border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">
            Enter another session
          </button>
        </section>
      </main>
    )
  }

  if (!session) {
    return (
      <main className="page-enter flex min-h-screen items-center justify-center px-6">
        <p className="inline-flex items-center gap-2 text-slate-600" role="status">
          <span className="h-4 w-4 animate-spin rounded-full border-2 border-indigo-200 border-t-indigo-600" aria-hidden="true" />
          Loading session...
        </p>
      </main>
    )
  }

  return (
    <main className="page-enter min-h-screen px-4 pb-6 pt-16 sm:px-6 sm:pb-10 sm:pt-16">
      <section className="mx-auto max-w-5xl">
        <header className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6">
          <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-start">
            <div>
              <p className="text-sm font-bold uppercase tracking-[0.16em] text-indigo-600">Round {session.roundNumber}</p>
              <h1 className="mt-2 text-2xl font-bold text-slate-900 sm:text-3xl">Session {session.sessionId}</h1>
              <div className="mt-3 flex flex-wrap items-center gap-2">
                <span className="inline-flex items-center gap-1.5 rounded-full bg-slate-100 px-3 py-1 text-sm text-slate-600">
                  <Users size={14} aria-hidden="true" />
                  {session.participants.length} participant(s)
                </span>
                <span className="inline-flex items-center gap-1.5 rounded-full bg-slate-100 px-3 py-1 text-sm text-slate-600" role="status">
                  {connectionState === 'Disconnected' ? <WifiOff size={14} aria-hidden="true" /> : <Wifi size={14} aria-hidden="true" />}
                  {connectionState}
                </span>
              </div>
            </div>
            <span className={`inline-flex items-center gap-2 self-start rounded-full px-3 py-1.5 text-sm font-bold ${session.roundStatus === 'Revealed' ? 'bg-emerald-50 text-emerald-700' : 'bg-amber-50 text-amber-700'}`}>
              {session.roundStatus === 'Revealed' ? <Eye size={15} aria-hidden="true" /> : <Hourglass size={15} aria-hidden="true" />}
              {session.roundStatus === 'Revealed' ? 'Results revealed' : 'Waiting for votes'}
            </span>
          </div>
        </header>
        {actionError && <p className="mt-4 rounded-lg bg-red-50 px-4 py-3 text-sm text-red-700" role="alert">{actionError}</p>}
        {session.roundStatus === 'Revealed' && (
          <div className="mt-6 rounded-2xl border border-indigo-100 bg-indigo-50 p-5 text-center">
            <p className="text-sm font-semibold uppercase tracking-wide text-indigo-600">Average</p>
            <p className="mt-1 text-3xl font-bold text-slate-900">{session.average ?? 'No votes yet'}</p>
          </div>
        )}
        {isAdmin && (
          <div className="mt-6 flex flex-wrap gap-3">
            <button type="button" onClick={startNewHand} className="rounded-xl border border-slate-300 bg-white px-4 py-3 font-semibold text-slate-800 shadow-sm hover:border-indigo-300">
              New hand
            </button>
            {session.roundStatus === 'Voting' && (
              <button type="button" onClick={revealHand} className="rounded-xl bg-indigo-600 px-4 py-3 font-semibold text-white shadow-sm hover:bg-indigo-700">
                Show hand
              </button>
            )}
            <button type="button" onClick={() => setShowEndConfirmation(true)} className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 font-semibold text-red-700 shadow-sm hover:border-red-300">
              End session
            </button>
          </div>
        )}
        {session.roundStatus === 'Voting' && (
          <div className="mt-8">
            <h2 className="text-lg font-bold text-slate-900">Choose a card</h2>
            <p className="mt-1 text-sm text-slate-500">Your selection stays private until the hand is revealed.</p>
            <div className="mt-4 flex flex-wrap gap-3">
              {[1, 2, 3, 5, 8, 13].map(card => (
                <button
                  key={card}
                  type="button"
                  onClick={() => void submitVote(card)}
                  aria-pressed={ownCard === card}
                  className={`flex h-20 w-14 items-center justify-center rounded-xl border-2 text-xl font-bold shadow-sm transition motion-safe:hover:-translate-y-0.5 motion-safe:hover:shadow-md ${ownCard === card ? 'border-indigo-600 bg-indigo-50 text-indigo-700 ring-4 ring-indigo-100' : 'border-slate-300 bg-white text-slate-900 hover:border-indigo-300'}`}
                  aria-label={`Vote ${card}`}
                >
                  {card}
                </button>
              ))}
            </div>
          </div>
        )}
        <div className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-4 lg:grid-cols-4" aria-label="Participants">
          {session.participants.map((participant) => (
            <article key={participant.participantId} className="rounded-2xl border border-slate-200 bg-white p-3 text-center shadow-sm sm:p-5">
              <div className={`mx-auto flex h-28 w-20 items-center justify-center rounded-xl border-2 px-1 text-center text-3xl font-bold ${session.roundStatus === 'Revealed' && participant.selectedCard !== null ? 'border-indigo-600 bg-white text-slate-900 shadow-md' : participant.hasVoted ? 'border-red-500 bg-slate-900 text-white shadow-md' : 'border-slate-300 bg-slate-900 text-white'}`}>
                {session.roundStatus === 'Revealed'
                  ? (participant.selectedCard ?? <span className="text-xs leading-tight">No vote</span>)
                  : '◆'}
              </div>
              <h2 className="mt-4 truncate font-bold text-slate-900" title={participant.name}>{participant.name}</h2>
              <div className="mt-1 min-h-5">
                {participant.isAdmin && <p className="text-xs font-bold uppercase tracking-wide text-indigo-600">Administrator</p>}
                {!participant.isAdmin && participant.isConnected && <p className="text-xs text-slate-400">Connected</p>}
                {!participant.isConnected && <p className="text-xs font-semibold text-amber-600">Disconnected</p>}
              </div>
            </article>
          ))}
        </div>
        {showEndConfirmation && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/40 px-6" role="presentation">
            <section className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl" role="dialog" aria-modal="true" aria-labelledby="end-session-title">
              <h2 id="end-session-title" className="text-xl font-bold text-slate-900">
                Are you sure you want to end this session?
              </h2>
              <div className="mt-6 flex justify-end gap-3">
                <button type="button" onClick={() => setShowEndConfirmation(false)} className="rounded-xl border border-slate-300 px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">
                  Cancel
                </button>
                <button type="button" onClick={() => void endSession()} className="rounded-xl bg-red-600 px-4 py-2.5 font-semibold text-white hover:bg-red-700">
                  End session
                </button>
              </div>
            </section>
          </div>
        )}
      </section>
    </main>
  )
}
