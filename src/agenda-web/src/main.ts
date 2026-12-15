import { createApp } from 'vue'
import PrimeVue from 'primevue/config'
import { definePreset } from '@primeuix/themes'
import Aura from '@primeuix/themes/aura'
import Agenda from './Agenda.vue'
import './styles/tokens.css'
import './styles/base.css'
import './styles/wallpapers.css'

const TemaAgenda = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#eefaf4',
      100: '#d5f2e4',
      200: '#aee4cb',
      300: '#7ad0aa',
      400: '#45b787',
      500: '#17634b',
      600: '#145540',
      700: '#114535',
      800: '#0e372b',
      900: '#0b2c22',
      950: '#061a14',
    },
  },
})

createApp(Agenda)
  .use(PrimeVue, {
    theme: {
      preset: TemaAgenda,
      options: {
        darkModeSelector: '.tema-escuro',
      },
    },
  })
  .mount('#app')
