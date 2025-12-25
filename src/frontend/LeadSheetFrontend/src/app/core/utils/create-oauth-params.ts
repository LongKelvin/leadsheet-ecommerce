import { OAuthConfig, OAuthGrantType } from "../config/oauth-config";

export function createOAuthParams(
  grantType: OAuthGrantType,
  params: {
    code?: string;
    codeVerifier?: string;
    username?: string;
    password?: string;
    refreshToken?: string;
  }
): URLSearchParams {
  const body = new URLSearchParams({
    grant_type: grantType,
    client_id: OAuthConfig.clientId,
  });

  switch (grantType) {
    case OAuthGrantType.AuthorizationCode:
      if (!params.code || !params.codeVerifier) {
        throw new Error('Missing code or code_verifier for authorization_code grant');
      }
      body.set('code', params.code);
      body.set('redirect_uri', OAuthConfig.redirectUri);
      body.set('code_verifier', params.codeVerifier);
      break;

    case OAuthGrantType.Password:
      if (!params.username || !params.password) {
        throw new Error('Missing username or password for password grant');
      }
      body.set('username', params.username);
      body.set('password', params.password);
      body.set('scope', OAuthConfig.scope);
      break;

    case OAuthGrantType.RefreshToken:
      if (!params.refreshToken) {
        throw new Error('Missing refresh_token for refresh_token grant');
      }
      body.set('refresh_token', params.refreshToken);
      break;

    default:
      throw new Error(`Unsupported grant type: ${grantType}`);
  }

  return body;
}
