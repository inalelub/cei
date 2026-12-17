import { headers } from 'next/headers'

/**
 * How many reverse proxies sit in front of this server and add to `X-Forwarded-For`
 * (a load balancer, an ingress...). `0` when browsers connect straight to it, as in development.
 */
const TRUSTED_PROXY_COUNT = Math.max(0, Number.parseInt(process.env.TRUSTED_PROXY_COUNT ?? '0', 10) || 0)

/**
 * Picks the browser's address out of the `X-Forwarded-For` this server received.
 *
 * Entries on the left can be written by the browser, so the address is counted from the right:
 * each trusted proxy appends the address it was called from, and Next.js fills the header with the
 * connection's address only when it is missing. With no proxy, the browser can therefore send its own
 * header and pick any address, which is why a deployment should sit behind at least one proxy.
 */
export function clientIpFrom(forwardedFor: string | null, trustedProxyCount: number): string | null {
    const entries = (forwardedFor ?? '').split(',').map((entry) => entry.trim()).filter(Boolean)
    const index = entries.length - Math.max(trustedProxyCount, 1)
    return index >= 0 ? entries[index] : null
}

/**
 * Passes the browser's address on to the API, which counts auth attempts per address.
 * Without it every request would carry this server's address and all users would share one limit.
 * The API only believes the header from this server's address (see the backend's ForwardedHeadersSetup).
 */
export async function forwardedForHeader(): Promise<Record<string, string>> {
    const clientIp = clientIpFrom((await headers()).get('x-forwarded-for'), TRUSTED_PROXY_COUNT)
    return clientIp ? { 'X-Forwarded-For': clientIp } : {}
}
