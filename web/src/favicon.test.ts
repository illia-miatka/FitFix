// @vitest-environment node -- a filesystem test, like theme.test.ts.

import { existsSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

/**
 * The favicon is the logo's mark with its colours written out, because a favicon has no page to read
 * the design tokens from. Written out is also how they drift, so this keeps them equal to the theme
 * (the one place `theme.test.ts` lets a colour be spelled) and checks the page links the file.
 */

const webRoot = fileURLToPath(new URL('..', import.meta.url));
const favicon = readFileSync(`${webRoot}public/favicon.svg`, 'utf8');
const theme = readFileSync(`${webRoot}src/theme.css`, 'utf8');
const html = readFileSync(`${webRoot}index.html`, 'utf8');

const token = (name: string) =>
  new RegExp(`--color-${name}:\\s*(#[0-9a-fA-F]{6})`).exec(theme)?.[1];

describe('the favicon', () => {
  it('is linked from the page and exists', () => {
    expect(existsSync(`${webRoot}public/favicon.svg`)).toBe(true);
    expect(html).toContain('<link rel="icon" type="image/svg+xml" href="/favicon.svg" />');
  });

  it('uses the colours of the theme, each the token the logo component names', () => {
    const colours = new Set(
      [...favicon.matchAll(/#[0-9a-fA-F]{6}/g)].map((m) => m[0].toLowerCase()),
    );

    expect(colours).toEqual(
      new Set(
        ['surface', 'border', 'original', 'accent', 'bg'].map((name) => token(name)?.toLowerCase()),
      ),
    );
  });

  it('names itself, as an image with a label', () => {
    expect(favicon).toContain('role="img"');
    expect(favicon).toContain('aria-label="TrackBack"');
  });
});
