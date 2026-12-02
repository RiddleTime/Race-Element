/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./index.html', './src/**/*.{html,ts,md,otf}'],
  theme: {
    extend: {
      /* Consistent spacing scale (4px base):
         1 = 4px, 2 = 8px, 3 = 12px, 4 = 16px, 6 = 24px, 8 = 32px.
         All spacing utilities (p*, m*, gap*, space-*) must use only these steps. */
      spacing: {
        0: '0',
        1: '0.25rem', // 4px
        2: '0.5rem', // 8px
        3: '0.75rem', // 12px
        4: '1rem', // 16px
        6: '1.5rem', // 24px
        8: '2rem', // 32px
      },
    },
  },
  plugins: [],
};
