import { decodeStatement } from './statement-text';

describe('the text of a statement', () => {
  it('reads UTF-8, and leaves out the mark that Excel puts in front', () => {
    expect(decodeStatement(bytesOf([0xef, 0xbb, 0xbf, 0x43, 0x61, 0x66, 0xc3, 0xa9]))).toBe('Café');
  });

  it('reads the older Windows encoding', () => {
    expect(decodeStatement(bytesOf([0x43, 0x61, 0x66, 0xe9]))).toBe('Café');
  });

  function bytesOf(values: number[]): ArrayBuffer {
    return new Uint8Array(values).buffer;
  }
});
