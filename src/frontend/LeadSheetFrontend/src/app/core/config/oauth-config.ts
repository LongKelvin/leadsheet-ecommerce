import { environment } from '../../../environments/environment';

export enum OAuthGrantType {
  AuthorizationCode = 'authorization_code',
  Password = 'password',
  RefreshToken = 'refresh_token',
}

export const OAuthConfig = environment.oauth;
