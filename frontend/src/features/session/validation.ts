export const NICKNAME_MIN_LENGTH = 3;
export const NICKNAME_MAX_LENGTH = 32;
export const PASSWORD_MIN_LENGTH = 6;

const NICKNAME_PATTERN = /^[A-Za-z0-9_]{3,32}$/;
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validateNickname(nickname: string): string | null {
  if (nickname.length === 0) {
    return "A nickname is required.";
  }

  if (!NICKNAME_PATTERN.test(nickname)) {
    return `A nickname must be ${NICKNAME_MIN_LENGTH} to ${NICKNAME_MAX_LENGTH} characters and may contain only letters, digits, or underscores.`;
  }

  return null;
}

export function validateUsername(username: string): string | null {
  if (username.length === 0) {
    return "Username is required.";
  }

  if (!NICKNAME_PATTERN.test(username)) {
    return `Username must be ${NICKNAME_MIN_LENGTH} to ${NICKNAME_MAX_LENGTH} characters and may contain only letters, digits, or underscores.`;
  }

  return null;
}

export function validatePassword(password: string): string | null {
  if (password.length === 0) {
    return "Password is required.";
  }

  if (password.length < PASSWORD_MIN_LENGTH) {
    return `Password must be at least ${PASSWORD_MIN_LENGTH} characters.`;
  }

  return null;
}

export function validateEmail(email?: string): string | null {
  if (!email || email.trim().length === 0) {
    return null;
  }

  if (!EMAIL_PATTERN.test(email.trim())) {
    return "Please enter a valid email address.";
  }

  return null;
}
