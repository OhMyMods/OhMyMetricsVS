import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

export default defineConfig({
  site: 'https://ohmymods.github.io',
  base: '/OhMyMetricsVS',
  integrations: [
    starlight({
      title: 'OhMyMetrics',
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
