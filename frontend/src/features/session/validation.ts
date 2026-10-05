export const NICKNAME_MIN_LENGTH = 3;
export const NICKNAME_MAX_LENGTH = 32;

const NICKNAME_PATTERN = /^[A-Za-z0-9_]{3,32}$/;

export function validateNickname(nickname: string): string | null {
  if (nickname.length === 0) {
    return "A nickname is required.";
  }

  if (!NICKNAME_PATTERN.test(nickname)) {
    return `A nickname must be ${NICKNAME_MIN_LENGTH} to ${NICKNAME_MAX_LENGTH} characters and may contain only letters, digits, or underscores.`;
  }

  return null;
}
