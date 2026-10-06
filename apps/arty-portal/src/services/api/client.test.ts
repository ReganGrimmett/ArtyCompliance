import { afterEach, describe, expect, it } from 'vitest'
import axios, { AxiosHeaders, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios'
import { apiClient, setApiSecurityToken } from './client'

function captureTransport() {
  const requests: InternalAxiosRequestConfig[] = []
  const adapter: AxiosAdapter = async config => {
    requests.push(config)
    return { data: '{"accepted":true}', status: 200, statusText: 'OK', headers: new AxiosHeaders({ 'Content-Type': 'application/json' }), config }
  }
  return { requests, adapter }
}

afterEach(() => setApiSecurityToken(null))

describe('API client with the installed Axios runtime', () => {
  it('serializes governed request data and parses JSON with the current API token', async () => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-current-token')
    const payload = { expectedTargetOrganizationId: '10000000-0000-0000-0000-000000000001', expectedVersion: 2 }
    const response = await apiClient.post('/api/organizations/10000000-0000-0000-0000-000000000001/artimation/test', payload, { adapter: transport.adapter })
    expect(transport.requests).toHaveLength(1)
    expect(transport.requests[0].headers.get('Authorization')).toBe('Bearer test-only-current-token')
    expect(transport.requests[0].headers.get('Content-Type')).toBe('application/json')
    expect(JSON.parse(transport.requests[0].data)).toEqual(payload)
    expect(response.data).toEqual({ accepted: true })
  })

  it.each(['Bearer test-only-stale-token', false])('uses the current token instead of caller-supplied authorization %s', async header => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-current-token')
    await apiClient.get('/api/test', { adapter: transport.adapter, headers: { authorization: header } })
    expect(transport.requests[0].headers.get('Authorization')).toBe('Bearer test-only-current-token')
  })

  it.each(['authorization', 'Authorization', 'AUTHORIZATION', 'aUtHoRiZaTiOn'])('removes stale %s after sign-out', async header => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-previous-token')
    setApiSecurityToken(null)
    await apiClient.get('/api/test', { adapter: transport.adapter, headers: { [header]: 'Bearer test-only-stale-token' } })
    expect(transport.requests[0].headers.has('Authorization')).toBe(false)
    expect(apiClient.defaults.headers.common.Authorization).toBeUndefined()
  })

  it('uses the latest token when identity changes before queued dispatch', async () => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-previous-token')
    const response = apiClient.get('/api/test', { adapter: transport.adapter })
    setApiSecurityToken('test-only-current-token')
    await response
    expect(transport.requests[0].headers.get('Authorization')).toBe('Bearer test-only-current-token')
  })

  it('removes the previous token if sign-out happens before queued dispatch', async () => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-previous-token')
    const response = apiClient.get('/api/test', { adapter: transport.adapter })
    setApiSecurityToken(null)
    await response
    expect(transport.requests[0].headers.has('Authorization')).toBe(false)
  })
  it('does not send a request cancelled before dispatch', async () => {
    const transport = captureTransport()
    setApiSecurityToken('test-only-current-token')
    const controller = new AbortController()
    controller.abort()
    await expect(apiClient.get('/api/test', { adapter: transport.adapter, signal: controller.signal })).rejects.toSatisfy(axios.isCancel)
    expect(transport.requests).toHaveLength(0)
  })
})
