/**
 * Reads the bytes of a bank's CSV file. Some banks still write the older Windows encoding, and reading that as
 * UTF-8 would garble names such as Café. Bytes that aren't valid UTF-8 give it away.
 */
export function decodeStatement(bytes: ArrayBuffer): string {
  try {
    return new TextDecoder('utf-8', { fatal: true }).decode(bytes);
  } catch {
    return new TextDecoder('windows-1252').decode(bytes);
  }
}
