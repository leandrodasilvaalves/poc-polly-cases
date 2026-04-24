# Estudo básico de Polly

## Retry

1. **`MaxRetryAttempts`**:
   - Define o número máximo de tentativas de repetição antes de desistir.
   - Exemplo: `2` significa que serão feitas até 2 tentativas adicionais após a falha inicial.

2. **`BackoffType`**:
   - Especifica o tipo de atraso entre as tentativas.
   - Opções comuns:
     - `Constant`: Atraso fixo entre as tentativas.
     - `Exponential`: Atraso que aumenta exponencialmente a cada tentativa.
     - `Jitter`: Adiciona variação aleatória ao atraso para evitar picos de carga.

3. **`Delay`**:
   - Define o tempo de espera entre as tentativas.
   - Exemplo: `TimeSpan.FromSeconds(3)` adiciona um atraso de 3 segundos entre as tentativas.

4. **`ShouldHandle`**:
   - Define quais exceções ou resultados devem acionar uma nova tentativa.
   - Exemplo: `Handle<ArgumentException>()` repete a tentativa apenas para exceções do tipo `ArgumentException`.

5. **`OnRetry`**:
   - Callback executado após cada tentativa falha.
   - Útil para registrar logs ou executar ações específicas.
   - Exemplo: Registrar o número da tentativa e a exceção.

6. **`DelayGenerator`**:
   - Permite personalizar o cálculo do atraso entre as tentativas.
   - Exemplo: Retornar um atraso maior se o Circuit Breaker estiver aberto.


## Circuit Break

1. **`FailureRatio`**:
   - Define a porcentagem mínima de falhas (em relação ao total de chamadas) necessária para abrir o circuito.
   - Exemplo: `0.1` significa que 10% das chamadas precisam falhar para o circuito abrir.

2. **`SamplingDuration`**:
   - Especifica o período de tempo durante o qual as falhas e sucessos são contabilizados.
   - Exemplo: `TimeSpan.FromSeconds(10)` avalia as chamadas nos últimos 10 segundos.

3. **`MinimumThroughput`**:
   - Define o número mínimo de chamadas necessárias na janela de amostragem para que o Circuit Breaker seja ativado.
   - Exemplo: `3` significa que pelo menos 3 chamadas devem ocorrer para avaliar as falhas.

4. **`BreakDuration`**:
   - Especifica o tempo que o circuito permanecerá aberto antes de tentar reabrir.
   - Exemplo: `TimeSpan.FromSeconds(10)` mantém o circuito aberto por 10 segundos.

5. **`ShouldHandle`**:
   - Define quais exceções ou resultados devem ser tratados como falhas.
   - Exemplo: `Handle<ArgumentException>()` considera `ArgumentException` como uma falha.

6. **`OnOpened`**:
   - Callback executado quando o circuito é aberto.
   - Útil para registrar logs ou executar ações específicas.

7. **`OnClosed`**:
   - Callback executado quando o circuito é fechado novamente após o período de teste.

8. **`StateProvider`**:
   - Permite acessar o estado atual do Circuit Breaker (`Closed`, `Open`, `HalfOpen`).


# Referências:
- https://dotnetfiddle.net/hCuFwq?utm_source=substack&utm_medium=email&utm_campaign=polly-retry-circuit-breaker-timeout-policywrap-in-
- https://www.pollydocs.org/strategies/retry.html
- https://www.pollydocs.org/strategies/circuit-breaker.html