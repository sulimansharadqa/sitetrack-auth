import { RenderMode, ServerRoute } from '@angular/ssr';

// Pages behind login need the token in the browser, so the browser renders them.
export const serverRoutes: ServerRoute[] = [
  { path: 'login', renderMode: RenderMode.Prerender },
  { path: 'register', renderMode: RenderMode.Prerender },
  { path: 'forgot-password', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];