/**
 * Base URL of the API. Only server code calls the API, and the variable is read
 * when the app runs, so one frontend image works in every environment.
 */
export const API_INTERNAL_BASE_URL = process.env.API_INTERNAL_BASE_URL ?? "http://localhost:5102";
