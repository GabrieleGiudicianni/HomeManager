import axios from 'axios'

/**
 * Shared HTTP client. In development, the Vite proxy forwards /api to the .NET API.
 * In production, frontend and API will be served from the same origin.
 */
export const api = axios.create({
  baseURL: '/api',
  withCredentials: true,
})
