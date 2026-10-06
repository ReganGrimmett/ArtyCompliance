import axios from 'axios'

let activeApiSecurityToken:
  string | null = null

export const apiClient = axios.create({
  baseURL:
    import.meta.env
      .VITE_API_BASE_URL,

  headers: {
    'Content-Type':
      'application/json',
  },
})

apiClient.interceptors.request.use(
  config => {
    if (activeApiSecurityToken) {
      config.headers.set(
        'Authorization',
        `Bearer ${activeApiSecurityToken}`,
        true,
      )

      return config
    }

    config.headers.delete('Authorization')

    return config
  },
)

export function setApiSecurityToken(
  token: string | null,
) {
  activeApiSecurityToken =
    token

  if (token) {
    apiClient
      .defaults
      .headers
      .common
      .Authorization =
        `Bearer ${token}`

    return
  }

  delete apiClient
    .defaults
    .headers
    .common
    .Authorization
}