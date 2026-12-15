import { createApp } from 'vue'
import PrimeVue from 'primevue/config'
import Aura from '@primeuix/themes/aura'
import Agenda from './Agenda.vue'
import './estilo.css'

createApp(Agenda)
  .use(PrimeVue, { theme: { preset: Aura, options: { darkModeSelector: '.agenda-escura' } } })
  .mount('#app')
