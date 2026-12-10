import { useState } from 'react'
import type { FormEvent } from 'react'
import { ArrowLeft } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { joinSession } from '../services/api'

export function JoinSessionPage() {
  const [sessionId, setSessionId] = useState('')
  const [name, setName] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const navigate = useNavigate()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSubmitting(true)
    try {
      const response = await joinSession(sessionId, name)
      sessionStorage.setItem(`poker:${response.session.sessionId}:participantId`, response.participantId)
      sessionStorage.setItem(`poker:${response.session.sessionId}:participantCredential`, response.participantCredential)
      navigate(`/session/${response.session.sessionId}`, { state: response })
    } catch (exception) {
      setError(exception instanceof Error ? exception.message : 'Unable to join the session.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="page-enter flex min-h-screen items-center justify-center px-6 py-12">
      <section className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-lg shadow-slate-200/60 sm:p-8">
        <Link to="/" className="inline-flex items-center gap-2 text-sm font-semibold text-slate-600 hover:text-indigo-700">
          <ArrowLeft size={16} aria-hidden="true" /> Back
        </Link>
        <h1 className="mt-6 text-3xl font-bold text-slate-900">Enter session</h1>
        <form className="mt-6 space-y-5" onSubmit={handleSubmit}>
          <label className="block">
            <span className="mb-2 block text-sm font-semibold text-slate-700">Session ID</span>
            <input
              value={sessionId}
              onChange={(event) => setSessionId(event.target.value.replace(/\D/g, '').slice(0, 6))}
              inputMode="numeric"
              pattern="[0-9]{6}"
              maxLength={6}
              required
              className="w-full rounded-xl border border-slate-300 px-4 py-3 text-center font-mono text-xl tracking-[0.35em] outline-none focus:border-indigo-500 focus:ring-3 focus:ring-indigo-100"
              placeholder="123456"
            />
          </label>
          <label className="block">
            <span className="mb-2 block text-sm font-semibold text-slate-700">Your name</span>
            <input
              value={name}
              onChange={(event) => setName(event.target.value)}
              maxLength={50}
              required
              autoComplete="name"
              className="w-full rounded-xl border border-slate-300 px-4 py-3 outline-none focus:border-indigo-500 focus:ring-3 focus:ring-indigo-100"
              placeholder="Grace Hopper"
            />
          </label>
          {error && <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">{error}</p>}
          <button
            type="submit"
            disabled={submitting}
            className="w-full rounded-xl bg-indigo-600 px-5 py-3 font-semibold text-white shadow-md transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {submitting ? 'Entering...' : 'Enter session'}
          </button>
        </form>
      </section>
    </main>
  )
}
