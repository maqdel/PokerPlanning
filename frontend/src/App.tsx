import { useEffect, useState } from 'react'
import { Link, Navigate, Route, Routes } from 'react-router-dom'
import { LogIn, Plus, Radio } from 'lucide-react'
import { getHealth } from './services/api'
import { createSessionConnection } from './services/sessionConnection'
import { CreateSessionPage } from './pages/CreateSessionPage'
import { JoinSessionPage } from './pages/JoinSessionPage'
import { SessionPage } from './pages/SessionPage'
import { CognizantLogo } from './components/CognizantLogo'

function HomePage() {
  const [backendStatus, setBackendStatus] = useState('Connecting...')

  useEffect(() => {
    let disposed = false
    const connection = createSessionConnection()

    async function checkBackend() {
      try {
        await getHealth()
        await connection.start()
        const pong = await connection.invoke<string>('Ping', 'hello')
        if (!disposed) setBackendStatus(pong)
      } catch {
        if (!disposed) setBackendStatus('Backend unavailable')
      }
    }

    void checkBackend()

    return () => {
      disposed = true
      void connection.stop()
    }
  }, [])

  return (
    <main className="page-enter flex min-h-screen items-center justify-center px-6 py-12">
      <section className="w-full max-w-xl text-center" aria-labelledby="home-title">
        <div className="mb-6 inline-flex h-14 w-14 items-center justify-center rounded-2xl bg-indigo-600 text-2xl font-bold text-white shadow-lg shadow-indigo-200">
          PP
        </div>
        <h1 id="home-title" className="text-4xl font-bold tracking-tight text-slate-900 sm:text-5xl">
          Poker Planning
        </h1>
        <p className="mt-3 text-lg text-slate-600">
          Collaborative Scrum Planning Poker
        </p>
        <div className="mt-5 inline-flex items-center gap-2 rounded-full border border-slate-200 bg-white px-3 py-1.5 text-sm text-slate-600 shadow-sm" role="status">
          <Radio size={14} className={backendStatus === 'Backend unavailable' ? 'text-red-500' : 'text-emerald-500'} aria-hidden="true" />
          {backendStatus}
        </div>
        <div className="mt-10 grid gap-4 sm:grid-cols-2">
          <Link
            to="/create"
            className="flex items-center justify-center gap-2 rounded-xl bg-indigo-600 px-5 py-4 font-semibold text-white shadow-md transition hover:bg-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
          >
            <Plus size={20} aria-hidden="true" />
            Create session
          </Link>
          <Link
            to="/join"
            className="flex items-center justify-center gap-2 rounded-xl border border-slate-300 bg-white px-5 py-4 font-semibold text-slate-800 shadow-sm transition hover:border-indigo-300 hover:text-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
          >
            <LogIn size={20} aria-hidden="true" />
            Enter session
          </Link>
        </div>
      </section>
    </main>
  )
}

export default function App() {
  return (
    <>
      <CognizantLogo />
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/create" element={<CreateSessionPage />} />
        <Route path="/join" element={<JoinSessionPage />} />
        <Route path="/session/:sessionId" element={<SessionPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </>
  )
}
