export const USER_TOKEN_KEY = "placeprep_user_token";
export const GUEST_TOKEN_KEY = "placeprep_guest_token";
export const SESSION_TOKEN_KEY = "placeprep_token";
export const ADMIN_TOKEN_KEY = "placeprep_admin_token";

function readLocalStorage(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

function readSessionStorage(): Storage | null {
  try {
    return window.sessionStorage;
  } catch {
    return null;
  }
}

export function getStoredUserToken(): string | null {
  const storage = readLocalStorage();
  if (!storage) {
    return null;
  }

  try {
    return storage.getItem(USER_TOKEN_KEY) ?? storage.getItem(SESSION_TOKEN_KEY);
  } catch {
    return null;
  }
}

export function getStoredGuestToken(): string | null {
  const storage = readSessionStorage();
  if (!storage) {
    return null;
  }

  try {
    return storage.getItem(GUEST_TOKEN_KEY);
  } catch {
    return null;
  }
}

/**
 * Returns the active session token.
 * A guest token is scoped to the current tab, so it takes precedence over a
 * permanent account token stored in localStorage by another tab.
 */
export function getStoredToken(): string | null {
  return getStoredGuestToken() ?? getStoredUserToken();
}

/**
 * Returns true if the active token is a disposable guest token (from sessionStorage).
 */
export function isStoredTokenGuest(): boolean {
  return Boolean(getStoredGuestToken());
}

export function setStoredUserToken(token: string): void {
  const local = readLocalStorage();
  if (local) {
    try {
      local.setItem(USER_TOKEN_KEY, token);
      local.removeItem(SESSION_TOKEN_KEY);
    } catch {
      // Storage unavailable or quota exceeded
    }
  }

  // Clear any existing guest token when signing in with permanent user
  const session = readSessionStorage();
  if (session) {
    try {
      session.removeItem(GUEST_TOKEN_KEY);
    } catch {
      // ignore
    }
  }
}

export function setStoredGuestToken(token: string): void {
  const session = readSessionStorage();
  if (session) {
    try {
      session.setItem(GUEST_TOKEN_KEY, token);
    } catch {
      // Storage unavailable
    }
  }
}

/**
 * Backwards compatibility helper for existing callers.
 * Stores in user token slot.
 */
export function setStoredToken(token: string): void {
  setStoredUserToken(token);
}

export function clearAllTokens(): void {
  const local = readLocalStorage();
  if (local) {
    try {
      local.removeItem(USER_TOKEN_KEY);
      local.removeItem(SESSION_TOKEN_KEY);
    } catch {
      // ignore
    }
  }

  const session = readSessionStorage();
  if (session) {
    try {
      session.removeItem(GUEST_TOKEN_KEY);
    } catch {
      // ignore
    }
  }
}

export function clearStoredToken(): void {
  clearAllTokens();
}

export function getStoredAdminToken(): string | null {
  const storage = readLocalStorage();
  if (!storage) {
    return null;
  }

  try {
    return storage.getItem(ADMIN_TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setStoredAdminToken(token: string): void {
  const storage = readLocalStorage();
  if (!storage) {
    return;
  }

  try {
    storage.setItem(ADMIN_TOKEN_KEY, token);
  } catch {
    return;
  }
}

export function clearStoredAdminToken(): void {
  const storage = readLocalStorage();
  if (!storage) {
    return;
  }

  try {
    storage.removeItem(ADMIN_TOKEN_KEY);
  } catch {
    return;
  }
}
