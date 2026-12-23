import { redirect } from 'next/navigation'
import { API_INTERNAL_BASE_URL } from '@/lib/api'

/**
 * Target of the link in the confirmation email: /confirm-email?email=…&token=…
 * It asks the API to confirm the account, then sends the visitor to a page with the result.
 * The redirects drop the token from the address bar.
 */
export async function GET(request: Request) {
    const { searchParams } = new URL(request.url)
    const email = searchParams.get('email')
    const token = searchParams.get('token')

    if (!email || !token) redirect('/email-confirmation-failed')

    let outcome: 'confirmed' | 'invalid' | 'identity-number-taken' | 'unavailable'

    try {
        const query = new URLSearchParams({ email, token })
        const response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/confirm-email?${query}`, { cache: 'no-store' })

        if (response.ok) outcome = 'confirmed'
        else if (response.status === 400) outcome = 'invalid' // a bad or expired link, or an unknown email
        else if (response.status === 409) outcome = 'identity-number-taken' // another account has this ID number; the API deleted this one
        else outcome = 'unavailable' // e.g. 429 (too many requests) or a server error
    } catch {
        outcome = 'unavailable'
    }

    // redirect() works by throwing, so it must stay outside the try/catch above.
    if (outcome === 'confirmed') redirect('/email-confirmed')
    // Keep the email (not the token) so the failure page can prefill "send me a new link".
    if (outcome === 'invalid') redirect(`/email-confirmation-failed?${new URLSearchParams({ email })}`)
    if (outcome === 'identity-number-taken') redirect('/email-confirmation-failed?reason=identity-number-taken')
    redirect('/email-confirmation-failed?reason=unavailable')
}
