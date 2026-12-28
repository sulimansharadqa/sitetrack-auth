import { ammanToUtc } from './audit-service';

describe('ammanToUtc', () => {
  it('turns an Amman day into its UTC start and end', () => {
    expect(ammanToUtc('2026-12-28', '00:00:00.000')).toBe('2026-12-27T21:00:00.000Z');
    expect(ammanToUtc('2026-12-28', '23:59:59.999')).toBe('2026-12-28T20:59:59.999Z');
  });
});
