import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Logo } from './Logo';

describe('the logo', () => {
  it('says the name as text, so it is read as a word and not as a picture', () => {
    render(<Logo />);

    expect(screen.getByText('Track', { exact: false })).toBeInTheDocument();
    expect(document.body.textContent).toBe('TrackBack');
  });

  it('hides the mark from assistive technology: the name beside it is what says it', () => {
    const { container } = render(<Logo />);

    const mark = container.querySelector('svg');
    expect(mark).toHaveAttribute('aria-hidden', 'true');
    expect(mark).toHaveAttribute('focusable', 'false');
  });

  it('draws the mark in the design tokens and no colour of its own', () => {
    const { container } = render(<Logo />);

    const classes = [...container.querySelectorAll('svg *')].map((node) =>
      node.getAttribute('class'),
    );
    expect(classes).toEqual(
      expect.arrayContaining(['stroke-original', 'stroke-accent', 'fill-surface stroke-border']),
    );
    expect(container.innerHTML).not.toMatch(/#[0-9a-f]{3,8}\b/i);
  });
});
