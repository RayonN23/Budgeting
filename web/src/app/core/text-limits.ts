import { maxLength, SchemaPath } from '@angular/forms/signals';

/** The longest texts the API accepts. */
export const TEXT_LIMITS = { name: 100, description: 200, symbol: 20 } as const;

/** The browser stops the typing there as well, so the message is only for text that came from elsewhere. */
export function limitLength(path: SchemaPath<string>, longest: number): void {
  maxLength(path, longest, { message: `Use ${longest} characters or fewer` });
}
