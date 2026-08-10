import {
  PublicClientApplication,
  type Configuration,
} from '@azure/msal-browser'

const portalClientId =
  '4deca113-e138-4822-a65d-899dd4577c72'

export const artyApiScope =
  'api://249ba476-14d8-46cd-8610-395974a7d64e/access_as_user'

const msalConfig: Configuration = {
  auth: {
    clientId: portalClientId,
    authority:
      'https://login.microsoftonline.com/organizations',
    redirectUri:
      `${window.location.origin}/redirect.html`,
    postLogoutRedirectUri:
      window.location.origin,
  },
  cache: {
    cacheLocation: 'sessionStorage',
  },
}

export const loginRequest = {
  scopes: [
    'openid',
    'profile',
    artyApiScope,
  ],
}

export const msalInstance =
  new PublicClientApplication(msalConfig)
