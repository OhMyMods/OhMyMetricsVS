import { copyFileSync, mkdirSync } from 'node:fs';
import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

mkdirSync(new URL('./public/', import.meta.url), { recursive: true });
copyFileSync(
  new URL('../assets/icon.svg', import.meta.url),
  new URL('./public/favicon.svg', import.meta.url),
);

export default defineConfig({
  site: 'https://ohmymods.github.io',
  base: '/OhMyMetricsVS',
  vite: {
    server: {
      fs: {
        allow: ['../assets'],
      },
    },
  },
  integrations: [
    starlight({
      title: 'OhMyMetrics',
      logo: {
        src: '../assets/icon.svg',
        alt: '',
      },
      social: [
        {
          icon: 'github',
          label: 'GitHub',
          href: 'https://github.com/OhMyMods/OhMyMetricsVS',
        },
      ],
      sidebar: [
        {
          label: 'Guides',
          items: [{ autogenerate: { directory: 'guides' } }],
        },
        {
          label: 'Reference',
          items: [{ autogenerate: { directory: 'reference' } }],
        },
      ],
    }),
  ],
});
