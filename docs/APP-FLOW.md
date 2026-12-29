# How the CEI voting portal works

This page follows a voter through the website, and shows which page opens at each step, which part of the system does the work, and which files to open if you want to change something. The diagrams use [Mermaid](https://mermaid.js.org/), which GitHub renders.

- [The big picture](#the-big-picture)
- [1. Register and confirm your email](#1-register-and-confirm-your-email)
- [2. Sign in](#2-sign-in)
- [3. Forgot your password](#3-forgot-your-password)
- [4. Vote](#4-vote)
- [Page map](#page-map)
- [Rules to know before contributing](#rules-to-know-before-contributing)

## The big picture

The browser only ever talks to the **Next.js frontend**. The frontend's server talks to the **API**. The API is the only part that touches the database and sends email.

```mermaid
flowchart LR
    B["Browser"] -->|"pages, forms"| F["Next.js frontend<br/>server components, server actions, route handlers"]
    F -->|"API_INTERNAL_BASE_URL<br/>sends the login cookie along"| A["ASP.NET Core API"]
    A --> D[("SQL Server")]
    A -->|"SMTP"| M["Mailpit in development<br/>a real mail server in production"]
    M -.->|"email with a link to a website page,<br/>built from Frontend:BaseUrl"| B
```

Two settings connect the pieces. They point in opposite directions:

| Setting | Lives in | What it is |
|---|---|---|
| `API_INTERNAL_BASE_URL` | the frontend | Where the frontend's **server** finds the API. Can be a private address. |
| `Frontend:BaseUrl` | the API | The **public address of the website**, used for the links in emails. |

## 1. Register and confirm your email

You cannot sign in until your email is confirmed.

```mermaid
sequenceDiagram
    actor U as Voter
    participant W as Website
    participant A as API
    participant M as Email

    U->>W: Opens /register and submits the form
    W->>A: POST /api/auth/register
    A->>A: Checks names, email, ID number, age 18+, phone number, address, username, password
    alt Email is new
        A->>M: Sends "Confirm your email" with a link to /confirm-email
    else Email already has an account
        A->>M: Sends "You already have an account" with links to /login and /forgot-password
    end
    A-->>W: 200 OK (the same answer in both cases)
    W-->>U: Shows /reg-success ("check your email")
    U->>M: Opens the email and clicks "Confirm my email"
    M->>W: GET /confirm-email?email=…&token=…
    W->>A: GET /api/auth/confirm-email
    alt Link is valid
        W-->>U: Redirects to /email-confirmed, then "Go to sign in"
    else Link is invalid, expired or the API is unreachable
        W-->>U: Redirects to /email-confirmation-failed
    end
    opt Link is invalid or expired
        U->>W: "Send me a new confirmation link" opens /resend-confirmation (email filled in)
        W->>A: POST /api/auth/resend-confirmation
        A->>M: Sends a new "Confirm your email"
        W-->>U: "Check your email" (the same message even if the address is unknown)
    end
```

- The link works for **15 minutes**.
- The API never reveals whether an email is registered. Registration, `resend-confirmation` and `forgot-password` answer the same way for a known and an unknown email, and `confirm-email` and `reset-password` answer an unknown email the same way as a bad link.
- `/confirm-email` is a *route handler*: it has no page of its own. It confirms the account, then redirects, so the token does not stay in the address bar. On failure it keeps the email (not the token) so `/resend-confirmation` can be filled in.
- `/resend-confirmation` can also be reached from `/reg-success` ("Didn't get the email?") and from `/login` when sign-in is refused because the email is not confirmed.

## 2. Sign in

```mermaid
flowchart TD
    L["/login"] -->|"submit"| S{"API answer"}
    S -->|"200: password correct"| C["The website saves the login cookie in the browser"]
    C --> LS["/log-success"]
    LS -->|"View parties"| P["/parties"]
    S -->|"401: wrong password, or account locked"| E1["'Invalid username or password' on /login"]
    S -->|"403: email not confirmed, password correct"| E2["'Confirm your email address before signing in' on /login"]
    E2 -->|"Send me a new confirmation link"| RC["/resend-confirmation"]
    S -->|"429"| E4["'Too many attempts' on /login"]
    S -->|"anything else"| E3["'Login failed. Please try again' on /login"]
    L -->|"Forgot your password?"| FP["/forgot-password"]
    L -->|"Register to vote"| R["/register"]
```

- After **5** wrong passwords in a row, the account is locked for **5 minutes**, whichever addresses the attempts come from. It unlocks by itself, or straight away when the owner resets their password.
- A locked account gets the same `401` as a wrong password, and an unconfirmed account gets the `403` only when the password is right, so the answer never reveals that an account exists.

The API answers a login with a **cookie**. The website's server stores it in the browser and sends it back to the API on every later request that needs a signed-in user (the ballot, voting, the profile). When signed in, the site header shows an account menu with **My profile**, the ballot and **Sign out**. Sign out deletes the cookie and goes to `/`.

## 3. Forgot your password

Two pages, joined by an email.

```mermaid
sequenceDiagram
    actor U as Voter
    participant W as Website
    participant A as API
    participant M as Email

    U->>W: "Forgot your password?" opens /forgot-password
    U->>W: Enters their email address
    W->>A: POST /api/auth/forgot-password
    A->>M: Sends "Reset your password" with a link to /reset-password
    W-->>U: "Check your email" (the same message even if the address is unknown)
    U->>M: Opens the email and clicks "Reset my password"
    M->>W: Opens /reset-password?email=…&token=…
    U->>W: Chooses a new password and confirms it
    W->>A: POST /api/auth/reset-password (email and token in the URL, password in the body)
    alt Success
        W-->>U: "Password changed" with a link to /login
    else Link invalid, expired or already used
        W-->>U: "This link doesn't work" with a link to request a new one
    else Password breaks the rules, or too many attempts
        W-->>U: Message on the form
    end
```

- The link works for **15 minutes** and only once.
- The new password must follow the same rules as registration: at least 8 characters, with an uppercase letter, a lowercase letter, a number and a special character.
- An unknown email and a bad link show the same message, so the page does not reveal who has an account.

## 4. Vote

Anyone can see the home page. Voting needs a signed-in voter who has not voted yet.

```mermaid
flowchart TD
    H["/ (home)"] --> P
    P["/parties<br/>the ballot"] -->|"pick a party"| V["/parties<br/>review your choice<br/>(same address)"]
    V -->|"Back to parties"| P
    V -->|"Cast vote"| ACT{"API answer"}
    ACT -->|"201: vote recorded"| T["/thank-you"]
    ACT -->|"409: already voted"| E1["'Our records show that you have already voted'"]
    ACT -->|"403: outside the voting period"| E4["'Voting has not opened yet' or 'Voting has closed'"]
    ACT -->|"not signed in"| E2["'Sign in to cast your vote'"]
    ACT -->|"any other error, such as too many requests"| E3["'Your vote could not be submitted'"]
    P -.->|"not signed in"| LG["/login"]
    P -.->|"already voted"| PR["/profile"]
    PR["/profile<br/>account details, password and voting status"] -->|"hasn't voted"| P
```

- `/parties` calls `requireVoterWhoHasNotVoted()` ([lib/session.ts](../frontend/lib/session.ts)). It sends signed-out visitors to `/login` and people who already voted to `/profile`.
- The confirmation step opens on `/parties` itself, and the errors above show there. The chosen party never appears in a URL: not in the page address (which stays in browser history) and not in the API call, which sends it in the request body. Proxies and hosting platforms log URLs with the client address and the time.
- The API only accepts votes during the [voting period](../README.md#voting-period).
- The API enforces **one vote per user** itself. The frontend checks are only for a good experience.
- Votes are anonymous: the database records that a user has voted, but not which party they chose. A vote row holds only the party, the hour it was cast and a random key, so the rows don't reveal the order in which votes were cast.

## Page map

| Page | What it does | Where it is |
|---|---|---|
| `/` | Landing page with election information and results | [app/page.tsx](../frontend/app/page.tsx) |
| `/register` | Registration form | [app/register](../frontend/app/register), [components/register-form.tsx](../frontend/components/register-form.tsx) |
| `/reg-success` | "Check your email" | [app/reg-success](../frontend/app/reg-success) |
| `/confirm-email` | Route handler: confirms the account and redirects | [app/confirm-email/route.ts](../frontend/app/confirm-email/route.ts) |
| `/email-confirmed` | Confirmation succeeded | [app/email-confirmed](../frontend/app/email-confirmed) |
| `/email-confirmation-failed` | Link invalid or expired | [app/email-confirmation-failed](../frontend/app/email-confirmation-failed) |
| `/resend-confirmation` | Ask for a new confirmation email | [app/resend-confirmation](../frontend/app/resend-confirmation), [components/resend-confirmation-form.tsx](../frontend/components/resend-confirmation-form.tsx) |
| `/login` | Sign-in form | [app/login](../frontend/app/login), [components/login-form.tsx](../frontend/components/login-form.tsx) |
| `/log-success` | "You're signed in" | [app/log-success](../frontend/app/log-success) |
| `/forgot-password` | Ask for a reset email | [app/forgot-password](../frontend/app/forgot-password), [components/forgot-password-form.tsx](../frontend/components/forgot-password-form.tsx) |
| `/reset-password` | Choose a new password | [app/reset-password](../frontend/app/reset-password), [components/reset-password-form.tsx](../frontend/components/reset-password-form.tsx) |
| `/parties` | The ballot, then the review of your choice | [app/parties](../frontend/app/parties), [components/party-list.tsx](../frontend/components/party-list.tsx), [components/vote-confirmation.tsx](../frontend/components/vote-confirmation.tsx) |
| `/thank-you` | Vote recorded | [app/thank-you](../frontend/app/thank-you) |
| `/profile` | Account details (editable apart from the ID number and email), password change and voting status | [app/profile](../frontend/app/profile) |

Where the work happens:

| What | Where |
|---|---|
| Calls to the API from forms (register, sign in, reset, vote) | [frontend/app/actions](../frontend/app/actions) |
| Reading the signed-in user, cookie handling | [frontend/lib/session.ts](../frontend/lib/session.ts) |
| Form rules (what the website checks before calling the API) | [frontend/lib/definitions.ts](../frontend/lib/definitions.ts) |
| API endpoints for accounts | [backend/Endpoints/IdentityEndpoints.cs](../backend/Endpoints/IdentityEndpoints.cs) |
| API endpoints for voting | [backend/Endpoints/VotingEndpoints.cs](../backend/Endpoints/VotingEndpoints.cs) |
| The emails and their links | [backend/Services/EmailLinks.cs](../backend/Services/EmailLinks.cs) |

## Rules to know before contributing

- **The browser never calls the API.** Pages, server actions and route handlers call it from the Next.js server. New API calls belong there too.
- **Emails link to website pages, never to API addresses.** Add a page, then point the email at it with `EmailLinks`.
- **Don't change data while a page renders.** Do it in a server action or a route handler.
- **This version of Next.js has breaking changes.** Read the matching guide in `frontend/node_modules/next/dist/docs/` before writing frontend code (see [frontend/AGENTS.md](../frontend/AGENTS.md)).
- To try the whole flow locally, run `aspire run` (see the [README](../README.md)) and read the emails in Mailpit.
