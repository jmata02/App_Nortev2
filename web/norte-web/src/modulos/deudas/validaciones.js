// Monto positivo con hasta dos decimales. Es solo un aviso temprano en la web: la regla que
// manda es la del API (IReglaMontoPositivo).
const FORMATO_MONTO = /^\d+(\.\d{1,2})?$/

export const esMontoValido = (texto) => FORMATO_MONTO.test(texto) && Number(texto) > 0
