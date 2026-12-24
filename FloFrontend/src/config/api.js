const configuredApiUrl = process.env.REACT_APP_API_URL;

const getApiBaseUrl = () => {
  if (configuredApiUrl) return configuredApiUrl;
  if (typeof window === 'undefined') return '';

  const { hostname, protocol } = window.location;
  if (hostname === 'localhost' || hostname === '127.0.0.1') {
    return '';
  }
  if (hostname.endsWith('.app.github.dev')) {
    return '';
  }
  return `${protocol}//${hostname}`;
};

export const API_BASE_URL = getApiBaseUrl();
