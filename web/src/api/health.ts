/**
 * `GET /health` as the footer reads it (Story 8.1): which build the service is. The page holds no
 * version of its own — the commit is the image's build argument, stated once by the service, so
 * what the footer shows and what the service says cannot differ.
 */

/** `HealthResponse`: the two members the footer needs; both null on a run that was not built as an image. */
export interface Build {
  readonly version: string | null;
  readonly builtOn: string | null;
}

/**
 * The build, or null when it cannot be told: the service did not answer, or answered something
 * else. The footer then says nothing, because "unknown" is not a thing to show a stranger.
 */
export async function fetchBuild(): Promise<Build | null> {
  try {
    const response = await fetch('/health');
    if (!response.ok) return null;

    const body: unknown = await response.json();
    if (typeof body !== 'object' || body === null) return null;

    const { version, builtOn } = body as Record<string, unknown>;
    return {
      version: typeof version === 'string' ? version : null,
      builtOn: typeof builtOn === 'string' ? builtOn : null,
    };
  } catch {
    return null;
  }
}
