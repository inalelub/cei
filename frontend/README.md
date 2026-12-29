# CEI — Frontend

The Next.js frontend for the CEI voting portal. It provides user registration, login, password recovery, a political party list, vote confirmation, and a post-vote thank-you page.

## Technologies

- **Next.js 16** — React framework with App Router
- **React 19** — UI rendering
- **TypeScript 5.9** — Type-safe application code
- **Tailwind CSS 4** — Utility-first styling
- **shadcn/ui** — Accessible component primitives (via Base UI)
- **Zod 4** — Schema validation
- **Bun** — Package manager and task runner

## Pages

| Route | Description |
|---|---|
| `/` | Landing page with election info and voter stats |
| `/register` | Create a new account |
| `/reg-success` | Registration confirmation |
| `/login` | Sign in |
| `/log-success` | Login success |
| `/forgot-password` | Request a password reset |
| `/reset-password` | Choose a new password (opened from the reset email: `?email=…&token=…`) |
| `/confirm-email` | Opened from the confirmation email. Confirms the account through the API, then redirects (no page of its own) |
| `/email-confirmed` | Shown after the email is confirmed |
| `/email-confirmation-failed` | Shown when the confirmation link is invalid or expired |
| `/resend-confirmation` | Request a new confirmation email (`?email=…` fills in the field) |
| `/parties` | Browse available political parties |
| `/vote/{partyId}` | Review a party and cast a vote |
| `/thank-you` | Confirmation after a successful vote |

## API Contract

Only the Next.js server calls the backend API; the browser does not. The API address defaults to `http://localhost:5102`. Set `API_INTERNAL_BASE_URL` to change it. It is read when the app runs, so changing it does not require a rebuild.

The auth and vote actions pass the browser's address to the API in `X-Forwarded-For` (`lib/client-ip.ts`), so the API's auth rate limit is counted per browser rather than shared by everyone. Set `TRUSTED_PROXY_COUNT` to the number of reverse proxies in front of this server (default `0`). See "Rate limits and client addresses" in the root README.

### Authentication (`/api/auth`)

- **POST** `/api/auth/register` — Register a new user
- **POST** `/api/auth/login` — Authenticate and establish a session cookie
- **POST** `/api/auth/forgot-password` — Email a password reset link
- **POST** `/api/auth/reset-password?email=…&token=…` — Set a new password (the `/reset-password` page's server action)
- **GET** `/api/auth/confirm-email?email=…&token=…` — Confirm the account (the `/confirm-email` route)
- **POST** `/api/auth/resend-confirmation` — Email a new confirmation link (the `/resend-confirmation` page's server action)

### Voting (`/api/voting`)

- **GET** `/api/voting/parties` — Fetch available parties (each item includes `id` and `name`, also accepts `partyId`/`partyName`)
- **POST** `/api/voting/vote?partyId={id}` — Cast a vote for a party

Voting endpoints require the authenticated session cookie. Server components load the parties and a server action casts the vote, both forwarding the user's cookie to the API.

## Prerequisites

- Node.js 20+
- Bun 1.4+
- The backend API running locally (or via Aspire/Compose)

## Getting Started

### Install dependencies

```bash
bun install
```

### Configure the API URL (optional)

Create a `.env.local` file to override the default:

```env
API_INTERNAL_BASE_URL=http://localhost:5102
```

### Run the dev server

```bash
bun run dev
```

Open http://localhost:3000 in a browser. Register, confirm your email (via Mailpit at http://localhost:8025), log in, and cast a vote.

## Project Structure

```
frontend/
├── app/                   # Pages, routes, and layouts
│   ├── page.tsx           # Landing page
│   ├── register/          # Registration flow
│   ├── login/             # Login flow
│   ├── forgot-password/   # Password recovery (request the email)
│   ├── reset-password/    # Choose a new password (opened from the email)
│   ├── confirm-email/     # Route handler: confirms the account, then redirects
│   ├── email-confirmed/   # Confirmation result pages
│   ├── email-confirmation-failed/
│   ├── resend-confirmation/ # Request a new confirmation email
│   ├── parties/           # Party listing
│   ├── vote/[partyId]/    # Vote confirmation
│   └── thank-you/         # Post-vote page
├── components/            # Shared UI components
│   ├── ui/                # shadcn/ui primitives (button, card, input, etc.)
│   ├── home/              # Landing page sections
│   ├── page-shell.tsx     # Page chrome: header, centered column, footer
│   ├── panel.tsx          # White content panel (Panel, PanelHeader)
│   ├── loading-status.tsx # Spinner shown while server data loads
│   ├── form-fields.tsx    # TextField, PasswordField, SubmitButton, FormAlert
│   ├── login-form.tsx     # Login form
│   ├── register-form.tsx  # Registration form
│   └── party-list.tsx     # Party listing component
├── lib/                   # Utilities and API helpers
│   ├── api.ts             # Backend API base URL
│   ├── parties.ts         # Server-side party loading
│   ├── session.ts         # Current user and session helpers
│   ├── definitions.ts     # Type definitions and form schemas
│   └── utils.ts           # General utilities
├── public/                # Static assets
│   └── party-logos/       # Party logos; the API's seeded LogoUrl values point here
├── package.json
├── Dockerfile
└── README.md
```

## Scripts

| Command | Description |
|---|---|
| `bun run dev` | Start the development server |
| `bun run build` | Create a production build |
| `bun run start` | Serve the production build |
| `bun run lint` | Run ESLint |
| `bun run lint:fix` | Run ESLint with auto-fix |
| `bun run typecheck` | Generate Next.js route types and run the TypeScript compiler |

CI runs `lint`, `typecheck` and `build` on every pull request to `main`.

## Authentication

The frontend sends login and registration requests to the backend. The username is optional when registering: left blank, the email becomes the username, and the voter signs in with their email. Login forwards the API's session cookie to the browser. The Next.js server forwards that cookie on party and voting requests. All voting routes enforce authentication and prevent duplicate votes on the backend side.

### Email links

The emails sent by the API link to this app, not to the API (the API builds them from its `Frontend:BaseUrl` setting):

- `/confirm-email?email=…&token=…` asks the API to confirm the account on the server, then redirects to `/email-confirmed` or `/email-confirmation-failed`. The token is not kept in the address bar. When the link is invalid or expired, the failure page offers `/resend-confirmation` with the email filled in.
- `/reset-password?email=…&token=…` shows the new password form. The server action sends the password to the API. A link that is invalid, expired or already used shows a page that offers to request a new one.

Links expire after 15 minutes.
