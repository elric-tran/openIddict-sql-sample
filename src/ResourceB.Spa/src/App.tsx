import { useEffect, useState } from 'react'
import { User, UserManager, WebStorageStateStore } from 'oidc-client-ts'
import './App.css'

const userManager = new UserManager({
  authority: 'http://localhost:5000',
  client_id: 'resource-b-spa',
  redirect_uri: 'http://localhost:5174/callback',
  post_logout_redirect_uri: 'http://localhost:5174',
  response_type: 'code',
  scope: 'openid profile email offline_access resource_b_api',
  userStore: new WebStorageStateStore({ store: window.localStorage }),
})

function App() {
  const [user, setUser] = useState<User | null>(null)
  const [apiResult, setApiResult] = useState<unknown>(null)

  useEffect(() => {
    if (window.location.pathname === '/callback') {
      userManager.signinRedirectCallback().then((signedIn) => {
        setUser(signedIn)
        window.history.replaceState({}, document.title, '/')
      })
      return
    }

    userManager.getUser().then(setUser)
  }, [])

  async function callApi(path: string) {
    const current = user ?? await userManager.getUser()
    if (!current?.access_token) return
    const response = await fetch(`http://localhost:5002${path}`, {
      headers: { Authorization: `Bearer ${current.access_token}` },
    })
    setApiResult(await response.json())
  }

  return (
    <main className="shell">
      <h1>Resource B SPA</h1>
      <p>Authorization Code Flow with PKCE against IdentityServer.</p>
      <nav className="actions">
        {!user && <button onClick={() => userManager.signinRedirect()}>Login</button>}
        {user && <button onClick={() => userManager.signoutRedirect()}>Logout</button>}
        {user && <button onClick={() => callApi('/api/b/profile')}>Profile</button>}
        {user && <button onClick={() => callApi('/api/b/data')}>Resource B Data</button>}
      </nav>
      <section className="card">
        <h2>User</h2>
        <pre>{JSON.stringify(user?.profile ?? null, null, 2)}</pre>
      </section>
      <section className="card">
        <h2>API Result</h2>
        <pre>{JSON.stringify(apiResult, null, 2)}</pre>
      </section>
    </main>
  )
}

export default App

