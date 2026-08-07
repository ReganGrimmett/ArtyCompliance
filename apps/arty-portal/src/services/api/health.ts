import { apiClient } from './client'

export interface HealthResponse {
  status: string
  service: string
  timestamp: string
}

export async function getHealth(): Promise<HealthResponse> {
  const response = await apiClient.get<HealthResponse>('/api/health')
  return response.data
}