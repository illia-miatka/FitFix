import { render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { SiteFooter } from './SiteFooter';
import { SolidarityStrip } from './SolidarityStrip';
import { uk } from '../i18n/uk';

describe('the solidarity footer', () => {
  it('says who the service is for, in the dictionary’s words', () => {
    render(<SiteFooter />);

    expect(screen.getByText(uk.solidarity.slogan)).toBeInTheDocument();
    expect(document.body.textContent).toContain(uk.solidarity.line);
  });

  it('puts the slogan on a line of its own, under the sentence', () => {
    render(<SiteFooter />);

    expect(screen.getByText(uk.solidarity.slogan)).toHaveClass('block');
  });

  it('links the state’s fundraising platform apart, telling it nothing about this page', () => {
    render(<SiteFooter />);

    const link = screen.getByRole('link', {
      name: `${uk.solidarity.support} · ${uk.solidarity.supportTarget}`,
    });
    expect(link).toHaveAttribute('href', 'https://u24.gov.ua');
    expect(link).toHaveAttribute('target', '_blank');
    expect(link).toHaveAttribute('rel', 'noopener noreferrer');
  });

  it('is a footer landmark, and its flag says nothing to a screen reader', () => {
    const { container } = render(<SiteFooter />);

    expect(container.querySelector('footer')).not.toBeNull();
    expect(container.querySelector('[aria-hidden="true"]')).not.toBeNull();
  });
});

function serviceStates(body: unknown, ok = true) {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) => {
      if (url !== '/health') throw new Error(`Unexpected request: ${url}`);
      return new Response(JSON.stringify(body), { status: ok ? 200 : 500 });
    }),
  );
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('the build line', () => {
  it('states the commit and the day exactly as the service does, never a value of its own', async () => {
    serviceStates({ status: 'ok', version: '44e3ef3', builtOn: '2026-11-30' });
    render(<SiteFooter />);

    expect(await screen.findByText(`${uk.build.label}: 44e3ef3 · 2026-11-30`)).toBeInTheDocument();
  });

  it('says plainly that a build with no commit is local, rather than showing a made-up one', async () => {
    serviceStates({ status: 'ok', version: null, builtOn: null });
    render(<SiteFooter />);

    expect(await screen.findByText(`${uk.build.label}: ${uk.build.local}`)).toBeInTheDocument();
  });

  it('shows no line when the service cannot be asked', async () => {
    serviceStates({ status: 'ok' }, false);
    render(<SiteFooter />);

    await vi.waitFor(() => expect(fetch).toHaveBeenCalled());
    // Let the refusal be read and acted on before looking: a line that appeared late would pass.
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(document.body.textContent).not.toContain(uk.build.label);
  });
});

describe('the solidarity strip', () => {
  it('is decoration: hidden from assistive technology, in the two flag tokens and no colour of its own', () => {
    const { container } = render(<SolidarityStrip />);

    expect(container.firstElementChild).toHaveAttribute('aria-hidden', 'true');
    expect(container.querySelector('.bg-ua-blue')).not.toBeNull();
    expect(container.querySelector('.bg-ua-yellow')).not.toBeNull();
    expect(container.innerHTML).not.toMatch(/#[0-9a-f]{3,8}\b/i);
  });
});
