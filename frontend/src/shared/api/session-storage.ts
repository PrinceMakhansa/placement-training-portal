export const SESSION_TOKEN_KEY = "placeprep_token";

function readLocalStorage(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

export function getStoredToken(): string | null {
  const storage = readLocalStorage();
  if (!storage) {
    return null;
  }

  try {
    return storage.getItem(SESSION_TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setStoredToken(token: string): void {
  const storage = readLocalStorage();
  if (!storage) {
    return;
  }

  try {
    storage.setItem(SESSION_TOKEN_KEY, token);
  } catch {
    return;
  }
}

export function clearStoredToken(): void {
  const storage = readLocalStorage();
  if (!storage) {
    return;
  }

  try {
    storage.removeItem(SESSION_TOKEN_KEY);
  } catch {
    return;
  }
}
