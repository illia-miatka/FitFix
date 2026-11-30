import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { SiteFooter } from './SiteFooter';
import { SolidarityStrip } from './SolidarityStrip';
import { uk } from '../i18n/uk';

describe('the solidarity footer', () => {
  it('says who the service is for, in the dictionary’s words', () => {
    render(<SiteFooter />);

    expect(screen.getByText(uk.solidarity.slogan)).toBeInTheDocument();
    expect(document.body.textContent).toContain(uk.solidarity.line);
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

describe('the solidarity strip', () => {
  it('is decoration: hidden from assistive technology, in the two flag tokens and no colour of its own', () => {
    const { container } = render(<SolidarityStrip />);

    expect(container.firstElementChild).toHaveAttribute('aria-hidden', 'true');
    expect(container.querySelector('.bg-ua-blue')).not.toBeNull();
    expect(container.querySelector('.bg-ua-yellow')).not.toBeNull();
    expect(container.innerHTML).not.toMatch(/#[0-9a-f]{3,8}\b/i);
  });
});
