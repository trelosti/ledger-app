const maxLength = 100;
const allowedCharacters = /^[A-Za-z0-9._~-]+$/;

export function referenceError(reference: string): string | null {
  if (reference.trim() === "") {
    return "Enter a reference.";
  }

  if (reference.length > maxLength) {
    return `Use at most ${maxLength} characters.`;
  }

  if (!allowedCharacters.test(reference) || reference === "." || reference === "..") {
    return "Use only Latin letters, digits, dots, hyphens, underscores or tildes, without spaces.";
  }

  return null;
}
