# SOLID — Documentação do projeto

Integração de Sistemas, 2026/2027. Estado em 28/12/2026: branch `main` no commit `65fa811`, mais o R10 e o R11 (secção 4), que ainda não têm commit.

Este documento mostra o que cada pessoa fez, o que falta e os erros encontrados quando se compara o projeto com o enunciado. É um documento interno do grupo. Para o relatório passam só a secção 7 (comandos cURL) e a secção 3 (base para o apêndice "quem fez o quê").

1. [Resumo](#1-resumo)
2. [Estado das tarefas R01 a R25](#2-estado-das-tarefas-r01-a-r25)
3. [O que cada pessoa fez e o que lhe falta](#3-o-que-cada-pessoa-fez-e-o-que-lhe-falta)
4. [Alterações da Pessoa B](#4-alterações-da-pessoa-b)
5. [Erros encontrados](#5-erros-encontrados)
6. [O que falta para entregar](#6-o-que-falta-para-entregar)
7. [R19: comandos cURL de applications e channels](#7-r19-comandos-curl-de-applications-e-channels)
8. [Como correr e como foi testado](#8-como-correr-e-como-foi-testado)
9. [Histórico de commits](#9-histórico-de-commits)

## 1. Resumo

O código está quase completo. O middleware tem CRUD e discovery dos quatro recursos, notificações por HTTP e MQTT e, desde agora, remoção automática por `dt-expiration`. O fluxo sensor → middleware → válvula passou no teste de integração (secção 8). Dos 14 erros da primeira revisão, 12 estão corrigidos.

O que ainda tira nota, por ordem de importância:

1. **Não há relatório no repositório**, e vale 15 %. Só existe a parte do R19 (secção 7).
2. **O Swagger está sem documentação** (R12, E08). O enunciado diz que a qualidade desta documentação é avaliada.
3. **A válvula pode reagir a um data-record apagado** (E15). Só acontece se houver no channel uma subscription MQTT para eliminações, mas pode aparecer numa demonstração.
4. **Há ficheiros pessoais e código sem uso no repositório** (E13).

Pesos do enunciado e estado de cada critério:

| Critério | Peso | Estado |
|---|---|---|
| CRUD + discovery de application | 15 % | Feito |
| CRUD + discovery de channel | 15 % | Feito |
| CRUD + discovery de data-record | 15 % | Feito |
| CRUD + discovery de subscription | 15 % | Feito |
| Remoção automática por `dt-expiration` | 5 % | Feito (R10 e R11) |
| Aplicação de teste (sensor e válvula) | 20 % | Feito. Na válvula faltam dois casos especiais (E15 e E16) |
| Relatório | 15 % | Só existe a parte dos cURL de applications e channels (secção 7) |

## 2. Estado das tarefas R01 a R25

| Tarefa | Pessoa | Estado | Notas |
|---|---|---|---|
| R01 Nomes únicos | C | Feito | Nome vazio ou repetido gera um nome novo |
| R02 Acesso só por resource-name | C | Feito | Usar o id da BD no URL dá 404 |
| R03 Discovery num data-record e nome `subs` | C | Feito | Devolve `[]`; criar `subs` dá 400 |
| R04 Discovery nos níveis de cima | A | Feito | Os 4 tipos funcionam na raiz e na application |
| R05 Validar `dt-expiration` | A | Feito | Aceita ISO 8601 ou vazio e guarda sempre em UTC |
| R06 Disparar notificações | C | Feito | |
| R07 Envio por HTTP | C | Feito | |
| R08 Envio por MQTT | D | Feito | Tópico igual ao do enunciado: `api/solid/app1/channel1` |
| R09 Formato da notificação | D | Feito | O código entrou no commit `7f259fe`, da Pessoa C |
| R10 Remoção automática | B | Feito | Secção 4 |
| R11 Notificação ao expirar | B | Feito | Secção 4 |
| R12 Swagger | A | **Por fazer** | 14 operações sem descrição; só aparece o código 200 (E08) |
| R13 Sensor: registo ao arrancar | B | Feito | Secção 4 |
| R14 Sensor: medições | B | Feito | Secção 4 |
| R15 Válvula: registo ao arrancar | D | Feito | Cria application, channel e subscription MQTT |
| R16 Válvula: limiar | D | Feito | O limiar já se escolhe na janela |
| R17 XSD | C | Feito | `Other/notification.xsd` |
| R18 Válvula: XML | C | Feito | Uma notificação que falha o XSD é gravada e ignorada |
| R19 Relatório: cURL application/channel | B | Feito | Secção 7 |
| R20 Relatório: cURL data-record/subscription | D | Não está no repositório | Já não depende de nada |
| R21 Relatório: arquitetura e BD | A | Não está no repositório | |
| R22 Relatório: apps e notificações | D | Não está no repositório | Já não depende de nada |
| R23 Teste de integração | B + todos | Feito pela Pessoa B | Passou em Windows (secção 8); falta repetir com o grupo |
| R24 Preparar a entrega | A | Por fazer | Lista na secção 6 |
| R25 Perguntas ao professor | D | Sem registo no repositório | Perguntas em aberto na secção 6 |

## 3. O que cada pessoa fez e o que lhe falta

A coluna "Pessoa" segue a divisão de `SOLID_tarefas_fase2.docx` e, na fase 1, a de `endpoints.txt`. Os commits são os do histórico do Git.

### Pessoa A — Cristiana Pinto

**Feito**
- Base da API: controllers, Swagger ativo e porta 8765 (`d69888e`).
- `.gitignore` e limpeza dos ficheiros `bin/` e `obj/` que estavam no repositório (`e7a31a7`).
- Correção da base de dados: índices únicos e dados de exemplo criados no arranque; `seed.sql` passou a procurar o `channel1` dentro da `app1` (`18190de`).
- R04, discovery dos 4 tipos na raiz e na application (`eb0f87b`).
- R05: `dt-expiration` validada, convertida para UTC e igual no POST e no GET (`d1d52f2`, `95bd130`).
- Nomes inválidos de channel, erros da raiz em JSON e `identification.txt` completo (`d1a9645`).
- Correções em partes de outras pessoas: limiar configurável, tópico MQTT, humidades impossíveis e discovery de subscription (`6128c6e`, `65fa811`); variação da humidade no sensor (`2f0d187`).
- Endpoints de channel, segundo a divisão da fase 1. No Git aparecem no commit `e4c5f9c`, de Pedro Fidalgo. **Confirmar em grupo quem os fez**, porque o apêndice do relatório tem de dizer.

**Falta:** R12 (E08), R21 e R24.

**Erros em aberto na sua área:** E08.

### Pessoa B — Daniel Synchak

**Feito**
- Endpoints GET, POST, PUT e DELETE de application (`dac4b79`), depois passados para `SolidDatabase.cs` na reorganização `4e816da`.
- R13 e R14 no MoistureSensor, respostas de erro de application em JSON e R19 (`ff8bc41`; secções 4 e 7).
- Nomes inválidos de application (`32598fd`).
- R10 e R11, remoção automática e notificação ao expirar (secção 4, por fazer commit).
- R23, teste de integração em Windows (secção 8).

**Falta:** repetir o R23 com o grupo.

**Erros em aberto na sua área:** nenhum.

### Pessoa C — Pedro Fidalgo

**Feito**
- Criação do projeto e da solução (`b5c1a44`, `057daf8`, `9b4cdcd`).
- `schema.sql`, `seed.sql`, `identification.txt` e as primeiras interfaces das duas apps (`8979350`).
- Endpoints de data-record e criação de subscriptions, com validação ISO 8601 (`27ba470`).
- Nomes das tabelas e colunas iguais aos do enunciado (`e4c5f9c`) e SQL separado do controller (`4e816da`).
- Interfaces atuais das apps (`796faec`).
- Sensor ligado à API, nomes únicos, notificações e envio por HTTP (`7f259fe`).
- R02, R03, R17 e R18 (`a1bb1c3`).
- Correções dos erros da sua área: E02 (`4972afd`), E03 (`28a7363`), E04 (`15563c7`), E07 (`3fc3979`), E10 (`33528ae`) e E11 (`596ae60`).

**Falta:** nada do que lhe foi atribuído.

**Erros em aberto na sua área:** E13 (ficheiros e código sem uso).

### Pessoa D — Paulo Dalot (no Git, `wlovedallot`)

**Feito**
- Discovery na raiz e GET/DELETE de subscription (`c0350b5`).
- R08, envio por MQTT (`61a7ad3`).
- R15 e R16: a válvula regista-se sozinha, recebe por MQTT em vez de HTTP, volta a ligar se o broker cair e decide com um só limiar (`38c397a`).

Os erros E01, E05, E09 e E12, da sua área, foram corrigidos por Cristiana Pinto (`6128c6e`).

**Falta:** R20, R22 e R25.

**Erros em aberto na sua área:** E15 e E16.

## 4. Alterações da Pessoa B

### R10: remoção automática por `dt-expiration`

O enunciado pede que o middleware apague sozinho um data-record ou uma subscription quando a data atual ultrapassa a `dt-expiration`. Sem data, o recurso nunca é apagado.

Como funciona:

1. Em [Program.cs](Project/Solid.Api/Program.cs#L23), um ciclo corre a cada segundo enquanto a API está ligada.
2. Primeiro chama `db.DeleteExpiredSubscriptions()`, que apaga as subscriptions expiradas com um só `DELETE`.
3. Depois `db.GetExpiredDataRecords()` devolve os data-records expirados, e cada um é apagado.
4. Se houver um erro, fica escrito na consola da API e o ciclo tenta de novo no segundo seguinte.

A comparação das datas é feita pelo SQLite, em [SolidDatabase.cs](Project/Solid.Api/utils/SolidDatabase.cs#L550):

```sql
WHERE datetime(d.dt_expiration) < datetime('now')
```

### R11: notificação ao expirar

Um data-record que expira envia a mesma notificação `deletion` que um DELETE feito por um cliente. Para não repetir código, o que estava dentro do endpoint DELETE passou para o método `DeleteAndNotify`, em [SolidController.cs](Project/Solid.Api/Controllers/SolidController.cs#L260). O endpoint e o ciclo usam os dois esse método.

`DeleteAndNotify` e `NotifySubscribers` passaram a `static` e recebem a base de dados como parâmetro, porque o ciclo não corre dentro de um pedido HTTP e não tem um controller criado. O código de envio por HTTP e MQTT não mudou.

Perguntas prováveis na discussão:

- **Porquê apagar primeiro as subscriptions?** Para uma subscription que já expirou não receber a notificação de um data-record que expira no mesmo segundo.
- **Porquê `<` e não `<=`?** O enunciado diz "once the current date and time exceeds the value": tem de ultrapassar a data. Na prática, o recurso desaparece até cerca de 2 segundos depois da hora.
- **Porquê `datetime(...)` no SQL?** O `datetime('now')` do SQLite está em UTC e a API também guarda a data em UTC. Se houver datas antigas gravadas com fuso horário, a função converte-as antes de comparar.
- **O enunciado não proíbe ciclos destes?** Proíbe na válvula, para descobrir medições novas ("to detect new measurements"). A válvula continua a receber por MQTT. Aqui é o servidor a verificar as suas próprias datas.
- **E se a API estiver desligada à hora de expirar?** O recurso é apagado, com notificação, logo que a API volte a ligar.
- **E se um cliente apagar o data-record no mesmo instante?** Só um dos dois consegue apagar a linha, e só esse envia a notificação.
- **Para que serve o `_ =` antes de `Task.Run`?** O ciclo corre em paralelo e ninguém espera por ele, senão a API nunca chegava a `app.Run()`.

### R13 e R14: sensor

| Antes | O enunciado / a tarefa pede | Agora |
|---|---|---|
| Enviava de 5 em 5 segundos | Uma medição por segundo | Temporizador de 1 segundo |
| O valor vinha de um slider parado em 42 | O sensor gera o valor, de 0 a 100 % | Começa em 50 e varia até 2 pontos por segundo |
| Só criava a application e o channel no primeiro envio | Registo ao arrancar (R13) | Feito no evento `Loaded` da janela |
| Se o channel fosse apagado, dava erro 404 até reiniciar a app | — | Volta a criá-lo no envio seguinte |
| Dizia sempre "Ligado ao middleware", mesmo com a API desligada | — | Mostra o estado real do último envio |

A variação de 2 pontos foi feita por Cristiana Pinto (`2f0d187`), para as leituras não saltarem de um extremo ao outro. Antes o valor era `_random.Next(0, 101)`.

Tudo está em [MainWindow.axaml.cs](Project/Solid.MoistureSensor/Views/MainWindow.axaml.cs), com o que foi dado nas aulas: `HttpClient` (Ficha 3), `Loaded += async (_, _) => ...` (Ficha 6) e o `DispatcherTimer` indicado no documento das tarefas.

1. Ao abrir, a janela chama `SendReadingAsync()`. O temporizador chama o mesmo método a cada segundo.
2. `SendReadingAsync()` gera o valor, mostra-o e chama `EnsureResourcesAsync()`.
3. `EnsureResourcesAsync()` (R13) faz GET à application e ao channel. Só faz POST se a resposta for 404. Depois de correr bem, `_resourcesEnsured` evita repetir estes pedidos.
4. O valor segue num POST de um data-record com `content-type: text/plain` e `content` igual ao número.

Perguntas prováveis na discussão:

- **Porquê `Next(-2, 3)`?** O limite superior não está incluído, por isso dá -2, -1, 0, 1 ou 2.
- **Para que serve o `Math.Clamp`?** Mantém o valor entre 0 e 100, como pede o enunciado.
- **Porquê `DispatcherTimer`?** Corre na thread da interface, por isso pode mudar os textos diretamente.
- **Para que serve `_isSending`?** Se um envio demorar mais de um segundo, impede que outro comece por cima. A leitura desse segundo é mostrada mas não é enviada.
- **Porquê `text/plain`?** A válvula lê o `content` como um número inteiro. Enviar JSON obrigava a mudar também a válvula.
- **E se a API estiver desligada?** O erro aparece na lista de envios e o sensor tenta de novo no segundo seguinte.

### Endpoints de application

**Erros em JSON.** O enunciado diz que "all data exchanged through the REST API must use the JSON format". Os quatro endpoints de application devolviam os erros em texto simples. Passaram a devolver `{ "error": "..." }`, sem mudar os códigos HTTP.

**Nomes inválidos.** O `POST /api/solid` aceitava nomes que depois não funcionam no URL. Criar a application `a/b` devolvia 201, mas o GET, o PUT e o DELETE dela davam 404, por isso ficava na base de dados sem se conseguir abrir nem apagar. O mesmo acontecia com `.` e `..`, que num URL querem dizer "esta pasta" e "a pasta de cima". Agora o POST responde `400` e não cria nada. A verificação está em `CreateApplication`, em [SolidController.cs](Project/Solid.Api/Controllers/SolidController.cs#L78):

```csharp
if (name is not null && (name.Contains('/') || name.Trim() is "." or ".."))
    return BadRequest(new { error = "'resource-name' não pode conter '/' nem ser '.' ou '..'." });
```

Perguntas prováveis na discussão:

- **Porquê recusar em vez de gerar um nome?** O enunciado só manda gerar um nome quando ele falta ou está repetido. Aqui o pedido está errado, e o cliente deve saber isso.
- **Porquê só estes nomes?** Foram testados também acentos, espaços, `%`, `?`, `#`, `+`, `&` e aspas. Todos funcionam no URL, porque o nome é codificado com `Uri.EscapeDataString`.
- **Porquê `name is not null`?** O nome é opcional. Sem ele, a API continua a gerar um.

## 5. Erros encontrados

### Em aberto

O E08, o E15 e o E16 foram confirmados com o programa a correr; o E13 foi visto nos ficheiros. Estão na área de outras pessoas e não foram corrigidos.

**E08 — Swagger sem documentação** (Pessoa A, R12)
- Teste: as 14 operações aparecem sem descrição e só com o código 200, quando a API também devolve 201, 204, 400 e 404. Nos POST e PUT de application e no PUT de channel, o body aparece vazio.
- Correção: descrições com `/// <summary>`, `[ProducesResponseType]` para cada código e exemplos de body.

**E15 — A válvula trata um data-record apagado como uma medição nova** (Pessoa D)
- Onde: [WaterValve/MainWindow.axaml.cs, linha 239](Project/Solid.WaterValve/Views/MainWindow.axaml.cs#L239). `HandleNotification` não olha para o `event`.
- Porque acontece: a subscription da válvula é só para criações, mas o tópico MQTT é o mesmo para os dois eventos. Se alguém criar outra subscription MQTT com `evt` 2 no `channel1`, a válvula também recebe os `deletion`.
- Teste: com a válvula fechada a 90 %, expirou um data-record antigo de 10 %. A válvula abriu e mostrou 10 %.
- Correção: em `HandleNotification`, depois da validação, terminar quando o `event` não for `creation`.
- Até estar corrigido: não ter a válvula aberta ao demonstrar o R11 por MQTT no `channel1`.

**E16 — A válvula deixa de receber se o `channel1` for apagado** (Pessoa D)
- Onde: [WaterValve/MainWindow.axaml.cs, linha 66](Project/Solid.WaterValve/Views/MainWindow.axaml.cs#L66). `StartAsync` só regista a subscription uma vez.
- Teste: com a válvula aberta, apagar e voltar a criar o `channel1`. O sensor recupera sozinho, mas a subscription da válvula foi apagada com o channel e ela não recebe mais nada.
- Solução imediata: fechar e abrir a válvula. O enunciado não fala deste caso, por isso é o grupo que decide se vale a pena corrigir.

**E13 — Código e ficheiros que não servem** (Pessoas A, C e D)
- `Library/` e `.local/`: ficheiros pessoais do computador, entraram no commit `7f259fe`. Apagar antes da entrega.
- `bd.txt`: ainda tem os nomes antigos das tabelas (`Aplicacao`, `tipo`, `descricao`).
- `SolidDatabase.cs`, a partir das linhas 153 e 189: dois métodos comentados.
- `MainViewModel.cs` nas duas apps: é criado em `App.axaml.cs`, mas nenhum controlo da janela o usa. O do sensor tem outro `Random` e outro temporizador, o que pode confundir na discussão. Para o apagar é preciso tirar também a linha `DataContext` de `App.axaml.cs`.
- Pacote `Microsoft.Data.Sqlite` no WaterValve: a válvula não acede à base de dados.
- O texto "Ligado ao middleware SOLID (MQTT)" da válvula é fixo, mesmo sem ligação.

### Corrigidos

Foram verificados de novo a 28/12/2026, com o código atual, e nenhum voltou a acontecer.

| Erro | O que acontecia | Área | Corrigido por |
|---|---|---|---|
| E01 | O limiar da válvula estava fixo a 40 % | D | Cristiana Pinto, `6128c6e` |
| E02 | Uma notificação que falha o XSD mexia na válvula | C | Pedro Fidalgo, `4972afd` |
| E03 | Nomes com acentos em data-records e subscriptions davam erro 500 | C | Pedro Fidalgo, `28a7363` |
| E04 | Apagar o data-record `abc` apagava também `ABC` | C | Pedro Fidalgo, `15563c7` |
| E05 | O tópico MQTT começava com uma `/` a mais | D | Cristiana Pinto, `6128c6e` |
| E06 | `dt-expiration` vazia era `""` no POST e `null` no GET | A | Cristiana Pinto, `d1d52f2` |
| E07 | Nomes com `/`, `.` ou `..` criavam recursos inacessíveis; apagar um data-record `.` apagava o channel | A, B, C | Daniel Synchak, `32598fd`; Cristiana Pinto, `d1a9645`; Pedro Fidalgo, `3fc3979` |
| E09 | Discovery inválido numa subscription devolvia 200 | D | Cristiana Pinto, `6128c6e` |
| E10 | Respostas de erro em texto simples | A, C, D | Cristiana Pinto, `d1a9645` e `6128c6e`; Pedro Fidalgo, `33528ae` |
| E11 | A API aceitava `tipo` em vez de `res-type` | C | Pedro Fidalgo, `596ae60` |
| E12 | A válvula aceitava humidades como 500 ou -7 | D | Cristiana Pinto, `6128c6e` |
| E14 | `identification.txt` sem grupo nem unidade curricular | A | Cristiana Pinto, `d1a9645` |

### Comportamentos a decidir em grupo

- **O sensor não envia `dt-expiration`**, por isso as leituras dele nunca são apagadas: são cerca de 3600 data-records por hora. Se o grupo quiser, basta o sensor enviar uma data, por exemplo uma hora depois.
- **Uma `dt-expiration` sem fuso horário é lida como UTC.** Em Portugal, no inverno é a hora local; no verão o recurso é apagado uma hora mais tarde do que a hora local escrita.
- **Nomes com `+` ou `#`** em applications e channels funcionam na API e por HTTP, mas a notificação MQTT não chega, porque o MQTT não aceita esses símbolos num tópico. Testado com os channels `c+1` e `c#1`.
- Apagar um channel ou uma application apaga os data-records que lá estão **sem enviar notificações**. O enunciado não esclarece este caso.
- Duas subscriptions com o mesmo endpoint e o mesmo evento recebem **uma** notificação, por causa do `SELECT DISTINCT`.
- A válvula grava **um ficheiro XML por notificação**, cerca de 3600 por hora com o sensor ligado. O enunciado fala em "an XML file".
- Cada notificação segue numa tarefa separada, por isso a ordem de chegada não está garantida. Num teste com dois data-records criados logo a seguir um ao outro, o segundo chegou primeiro, por MQTT e por HTTP.

### Hábitos a melhorar

- O commit `a1bb1c3` diz "R01, R02, R03, R06, R07, R17, R18 feito", mas o código de R01, R06 e R07 já tinha entrado em `7f259fe`. Um commit por tarefa, como nas correções de 28/12 da Pessoa C, torna mais fácil provar quem fez o quê.
- Antes de escrever "feito", reler a frase do enunciado e testar esse caso.
- Quem corrigir código de outra pessoa deve avisá-la. A discussão é individual, e cada um tem de saber explicar o código da sua parte tal como está agora.

## 6. O que falta para entregar

| Quem | O que falta |
|---|---|
| Pessoa A | R12 (Swagger), R21 (relatório: arquitetura e BD), R24 (pasta de entrega) |
| Pessoa D | R20 (relatório: cURL de data-record e subscription), R22 (relatório: apps e notificações), R25 (perguntas ao professor), E15 e E16 |
| Pessoa C | Limpeza do E13 |
| Todos | Repetir o teste de integração em conjunto (roteiro na secção 8) |

O R20 pode seguir o formato da secção 7. O R22 já pode ser escrito, porque o fluxo sensor → middleware → válvula não deve mudar mais.

### Perguntas ao professor (R25)

1. O texto do enunciado diz que `evt` pode ser "creation, deletion, or both", mas os requisitos só aceitam 1 ou 2. Para receber os dois eventos criam-se duas subscriptions?
2. O endpoint MQTT pode ser `mqtt://localhost:1883`? A API recusa `localhost:1883`.
3. Apagar um channel deve enviar uma notificação `deletion` por cada data-record?
4. "An XML file" é um único ficheiro ou pode ser um por notificação?

### Pasta de entrega (R24)

- [x] `identification.txt` com número do grupo e unidade curricular
- [ ] `Project/` com o código, sem `Library/` nem `.local/`
- [ ] `Report/` com o relatório em PDF ou DOCX (a pasta ainda não existe) e o apêndice com o que cada pessoa fez
- [x] `Other/` com `notification.xsd`
- [ ] `Data/` com `schema.sql`, `seed.sql` e **`solid.db`**. O `.gitignore` ignora os `.db`, por isso é preciso copiá-lo à mão. Abrir a API uma vez antes, para criar `app1`, `channel1`, `dr1` e `sub1`, e fechá-la antes de copiar

## 7. R19: comandos cURL de applications e channels

Os comandos funcionam na Linha de Comandos do Windows (cmd) e no Git Bash. No PowerShell as aspas são tratadas de outra forma, por isso é melhor usar o cmd. Correr pela ordem em que aparecem, com a API ligada em `http://localhost:8765`. As respostas são as que a API devolveu; as datas mudam a cada execução.

### 7.1 Applications

**Criar uma application** — `201 Created`

```bash
curl -i -X POST http://localhost:8765/api/solid -H "content-type: application/json" -d "{\"res-type\":\"application\",\"resource-name\":\"app-demo\",\"resource-desc\":\"Aplicacao de demonstracao\"}"
```

```json
{"res-type":"application","resource-name":"app-demo","resource-desc":"Aplicacao de demonstracao","dt-creation":"2026-12-27T01:53:19"}
```

O `resource-name` é opcional. Se faltar ou se já existir, a API gera um nome único e devolve-o na resposta.

**Obter uma application** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app-demo -H "content-type: application/json"
```

```json
{"res-type":"application","resource-name":"app-demo","resource-desc":"Aplicacao de demonstracao","dt-creation":"2026-12-27T01:53:19"}
```

**Atualizar uma application** — `200 OK`. Só a descrição pode mudar.

```bash
curl -i -X PUT http://localhost:8765/api/solid/app-demo -H "content-type: application/json" -d "{\"res-type\":\"application\",\"resource-desc\":\"Descricao atualizada\"}"
```

```json
{"res-type":"application","resource-name":"app-demo","resource-desc":"Descricao atualizada","dt-creation":"2026-12-27T01:53:19"}
```

**Apagar uma application** — está no fim da secção 7.2, porque apaga também os channels usados nos exemplos.

**Discovery de todas as applications** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid -H "content-type: application/json" -H "solid-discovery: application"
```

```json
["/api/solid/app1","/api/solid/app-demo"]
```

**Discovery de todos os channels do middleware** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid -H "content-type: application/json" -H "solid-discovery: channel"
```

```json
["/api/solid/app1/channel1"]
```

**Discovery de todos os data-records do middleware** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid -H "content-type: application/json" -H "solid-discovery: data-record"
```

```json
["/api/solid/app1/channel1/dr1"]
```

**Discovery de todas as subscriptions do middleware** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid -H "content-type: application/json" -H "solid-discovery: subscription"
```

```json
["/api/solid/app1/channel1/subs/sub1"]
```

**Discovery dos channels de uma application** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app1 -H "content-type: application/json" -H "solid-discovery: channel"
```

```json
["/api/solid/app1/channel1"]
```

**Discovery dos data-records de uma application** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app1 -H "content-type: application/json" -H "solid-discovery: data-record"
```

```json
["/api/solid/app1/channel1/dr1"]
```

**Discovery das subscriptions de uma application** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app1 -H "content-type: application/json" -H "solid-discovery: subscription"
```

```json
["/api/solid/app1/channel1/subs/sub1"]
```

### 7.2 Channels

**Criar um channel** — `201 Created`. O URL é o da application onde fica.

```bash
curl -i -X POST http://localhost:8765/api/solid/app-demo -H "content-type: application/json" -d "{\"res-type\":\"channel\",\"resource-name\":\"channel-demo\",\"resource-desc\":\"Channel de demonstracao\"}"
```

```json
{"res-type":"channel","resource-name":"channel-demo","resource-desc":"Channel de demonstracao","dt-creation":"2026-12-27T01:53:20"}
```

**Obter um channel** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app-demo/channel-demo -H "content-type: application/json"
```

```json
{"res-type":"channel","resource-name":"channel-demo","resource-desc":"Channel de demonstracao","dt-creation":"2026-12-27T01:53:20"}
```

**Atualizar um channel** — `200 OK`. Só a descrição pode mudar.

```bash
curl -i -X PUT http://localhost:8765/api/solid/app-demo/channel-demo -H "content-type: application/json" -d "{\"res-type\":\"channel\",\"resource-desc\":\"Descricao atualizada\"}"
```

```json
{"res-type":"channel","resource-name":"channel-demo","resource-desc":"Descricao atualizada","dt-creation":"2026-12-27T01:53:20"}
```

**Discovery dos data-records de um channel** — `200 OK`

```bash
curl -i -X GET http://localhost:8765/api/solid/app1/channel1 -H "content-type: application/json" -H "solid-discovery: data-record"
```

```json
["/api/solid/app1/channel1/dr1"]
```

**Discovery das subscriptions de um channel** — `200 OK`. O caminho inclui o nó virtual `subs`.

```bash
curl -i -X GET http://localhost:8765/api/solid/app1/channel1 -H "content-type: application/json" -H "solid-discovery: subscription"
```

```json
["/api/solid/app1/channel1/subs/sub1"]
```

**Discovery de um tipo que não pode existir dentro de um channel** — `200 OK` com lista vazia

```bash
curl -i -X GET http://localhost:8765/api/solid/app1/channel1 -H "content-type: application/json" -H "solid-discovery: application"
```

```json
[]
```

**Apagar um channel** — `204 No Content`. Apaga também os seus data-records e subscriptions.

```bash
curl -i -X DELETE http://localhost:8765/api/solid/app-demo/channel-demo
```

Sem corpo na resposta.

**Apagar uma application** — `204 No Content`. Apaga também tudo o que está dentro dela.

```bash
curl -i -X DELETE http://localhost:8765/api/solid/app-demo
```

Sem corpo na resposta.

### 7.3 Respostas de erro

**A application não existe** — `404 Not Found`

```bash
curl -i -X GET http://localhost:8765/api/solid/app-demo -H "content-type: application/json"
```

```json
{"error":"Application 'app-demo' não encontrada."}
```

**Falta o `res-type`** — `400 Bad Request`

```bash
curl -i -X POST http://localhost:8765/api/solid -H "content-type: application/json" -d "{\"resource-name\":\"app-demo\"}"
```

```json
{"error":"'res-type' é obrigatório e tem de ser 'application'."}
```

**O `resource-name` não é válido** — `400 Bad Request`. Não pode conter `/` nem ser `.` ou `..`, porque faz parte do URL.

```bash
curl -i -X POST http://localhost:8765/api/solid -H "content-type: application/json" -d "{\"res-type\":\"application\",\"resource-name\":\"app/demo\"}"
```

```json
{"error":"'resource-name' não pode conter '/' nem ser '.' ou '..'."}
```

**O channel não existe** — `404 Not Found`

```bash
curl -i -X GET http://localhost:8765/api/solid/app1/channel-demo -H "content-type: application/json"
```

```json
{"error":"Channel 'channel-demo' não encontrado na application 'app1'."}
```

**GET na raiz sem o cabeçalho de discovery** — `400 Bad Request`. O enunciado não permite uma operação genérica "get all".

```bash
curl -i -X GET http://localhost:8765/api/solid -H "content-type: application/json"
```

```json
{"error":"Header 'solid-discovery' em falta."}
```

## 8. Como correr e como foi testado

Cada programa corre num terminal diferente, a partir da raiz do repositório. O Mosquitto tem de estar ligado na porta 1883.

```bash
cd Project/Solid.Api
dotnet run
```

```bash
dotnet run --project Project/Solid.MoistureSensor
```

```bash
dotnet run --project Project/Solid.WaterValve
```

A API deve ser aberta dentro da pasta `Project/Solid.Api`, porque o caminho da base de dados em `appsettings.json` é relativo. O Swagger fica em `http://localhost:8765/swagger`.

### Demonstrar o R10 e o R11

Com a API ligada e a válvula fechada (por causa do E15), abrir um terminal na pasta do Mosquitto e deixá-lo à escuta:

```bash
mosquitto_sub -h localhost -v -t api/solid/app1/channel1
```

Noutro terminal, criar uma subscription para eliminações e um data-record que já expirou:

```bash
curl -i -X POST http://localhost:8765/api/solid/app1/channel1 -H "content-type: application/json" -d "{\"res-type\":\"subscription\",\"resource-name\":\"demo-exp\",\"evt\":2,\"endpoint\":\"mqtt://localhost:1883\"}"
```

```bash
curl -i -X POST http://localhost:8765/api/solid/app1/channel1 -H "content-type: application/json" -d "{\"res-type\":\"data-record\",\"resource-name\":\"dr-exp\",\"content-type\":\"text/plain\",\"content\":\"55\",\"dt-expiration\":\"2026-01-01T00:00:00\"}"
```

Cerca de um segundo depois aparece a notificação `deletion` no primeiro terminal, e o GET do data-record dá 404:

```bash
curl -i -X GET http://localhost:8765/api/solid/app1/channel1/dr-exp
```

No fim, apagar a subscription de demonstração:

```bash
curl -i -X DELETE http://localhost:8765/api/solid/app1/channel1/subs/demo-exp
```

### R23: teste de integração

Feito a 28/12/2026 em Windows, com as duas aplicações, a API e o Mosquitto a correr ao mesmo tempo. Serve também de roteiro para repetir com o grupo.

| Passo | Resultado |
|---|---|
| Abrir o sensor e a válvula com a API desligada | Nenhum fecha |
| Ligar a API | O sensor começa a enviar e a válvula cria a subscription MQTT sozinha |
| Contar durante 10 segundos | 10 data-records criados, 10 notificações recebidas, 10 ficheiros XML |
| Ver os valores | Entre 0 e 100, com variação até 2 pontos |
| Limiar 40 e humidade 53 | Válvula fechada |
| Mudar o limiar para 70 com o sensor ligado | A válvula abre na leitura seguinte |
| Limiar 70: enviar 70, 69, 100 e 0 | Fecha, abre, fecha, abre |
| Limiar 40: enviar 40, 39 e 90 | Fecha, abre, fecha |
| Notificação com `event` inválido | XML gravado, notificação ignorada, válvula igual |
| Humidade 500 | Ignorada |
| Data-record com `dt-expiration` | Apagado à hora certa; a válvula não recebe nada, porque só subscreve criações |

Na demonstração, a válvula pode demorar a abrir sozinha: o sensor começa em 50 % e varia devagar. Numa simulação com o limiar a 40 %, em metade dos casos demorou mais de 2 minutos. Para a ver abrir logo, subir o limiar acima da humidade atual.

### Outros testes

Os testes usaram bases de dados temporárias; a `Data/solid.db` não foi alterada. Os três projetos compilam sem erros nem avisos.

| Teste ao R10 e ao R11 | Resultado |
|---|---|
| `dt-expiration` sem fuso, com `Z`, `+05:00`, `-05:00` e com frações de segundo | Todos apagados 1 segundo ou menos depois da hora |
| Sem `dt-expiration`, vazia ou no futuro | Nunca são apagados |
| Subscription com `dt-expiration` | Apagada; não recebe mais notificações |
| Data no passado | 201 e apagado logo a seguir |
| Notificação ao expirar, por HTTP e por MQTT | Uma por data-record, com o data-record completo |
| Subscription para criações (`evt` 1) | Não recebe nada ao expirar |
| API desligada à hora de expirar | Apagado e notificado ao voltar a ligar |
| 300 data-records a expirar no mesmo segundo | Todos apagados em cerca de 7 segundos, 300 notificações, API sempre a responder |
| Erro na base de dados durante a remoção | Fica na consola e a remoção continua depois |
| Comparar os outros endpoints antes e depois | Respostas iguais |

| Teste ao sensor (R13 e R14), a 27/12/2026 | Resultado |
|---|---|
| Abrir o sensor com a API desligada e ligá-la depois | Não fecha, mostra o erro e começa a enviar sozinho |
| Apagar o `channel1` com o sensor aberto | Volta a criá-lo e continua a enviar |
| Apagar a `app1` e abrir o sensor | Cria `app1` e `channel1` |
| Fechar e abrir o sensor sem apagar nada | Não cria repetidos |

| Teste aos nomes de application | Resultado |
|---|---|
| Criar com `a/b`, `/`, `/a`, `a/`, `ção/é`, `.` e `..` | 400 em JSON e nada é criado |
| Criar com acentos, espaços e símbolos (`%`, `?`, `#`, `+`, `&`, `\`, aspas) | 201; GET, PUT e DELETE funcionam |
| Criar sem nome, com nome vazio ou repetido | 201 com um nome gerado |

Os comandos da secção 7 foram executados todos, pela ordem do documento, em Git Bash e em cmd. As respostas foram as indicadas.

**Não foi testado:** o programa em Mac ou Linux, vários sensores ao mesmo tempo, e o funcionamento durante horas seguidas.

## 9. Histórico de commits

| Data | Commit | Autor | O que mudou |
|---|---|---|---|
| 02/11 | `b5c1a44`, `057daf8`, `9b4cdcd` | Pedro Fidalgo | Criação da solução e dos três projetos |
| 20/11 | `d69888e` (PR #1) | Cristiana Pinto | Controllers, Swagger e porta 8765 |
| 20/11 | `8979350` (PR #2) | Pedro Fidalgo | Scripts SQL, identificação do grupo, primeiras interfaces |
| 21/11 | `06e0da3`, `3be408e` | wlovedallot | Cria e apaga `teste.txt`; sem efeito no projeto |
| 24/11 | `c9ef25e` | Pedro Fidalgo | Divisão de tarefas; também juntou a `solid.db` ao repositório |
| 24/11 | `c0350b5` | wlovedallot | Discovery na raiz, GET e DELETE de subscription |
| 26/11 | `e7a31a7` (PR #3) | Cristiana Pinto | `.gitignore` e limpeza de `bin/` e `obj/` |
| 29/11 | `dac4b79` | danielsynchak | GET, POST, PUT e DELETE de application |
| 29/11 | `27ba470` | Pedro Fidalgo | Endpoints de data-record e POST de subscription |
| 30/11 | `e4c5f9c` | Pedro Fidalgo | Tabelas com os nomes do enunciado; endpoints de channel |
| 30/11 | `4e816da` | Pedro Fidalgo | SQL passa do controller para uma classe própria |
| 03/12 | `796faec` | Pedro Fidalgo | Interfaces atuais das duas apps |
| 03/12 | `18190de` | Cristiana Pinto | Índices únicos e dados de exemplo no arranque |
| 07/12 | `eb0f87b` | Cristiana Pinto | R04 |
| 14/12 | `7f259fe` | Pedro Fidalgo | Sensor envia para a API; nomes únicos; notificações HTTP |
| 18/12 | `a1bb1c3` | Pedro Fidalgo | R02, R03, R17 e R18 |
| 18/12 | `61a7ad3` | wlovedallot | R08 |
| 19/12 | `38c397a` | wlovedallot | R15 e R16; a válvula passa de HTTP para MQTT |
| 27/12 | `ff8bc41` | danielsynchak | R13, R14, R19, erros de application em JSON e este documento |
| 27/12 | `32598fd` | danielsynchak | E07 nas applications |
| 27/12 | `d1d52f2`, `95bd130` | Cristiana Pinto | R05: `dt-expiration` validada e guardada em UTC (E06) |
| 27/12 | `d1a9645` | Cristiana Pinto | E07 nos channels, erros da raiz em JSON (E10) e `identification.txt` (E14) |
| 28/12 | `4972afd` | Pedro Fidalgo | R18: a válvula ignora notificações que falham o XSD (E02) |
| 28/12 | `28a7363`, `15563c7`, `3fc3979`, `33528ae`, `596ae60` | Pedro Fidalgo | E03, E04, E07, E10 e E11, um por commit |
| 28/12 | `8bfe554` | Pedro Fidalgo | Atualiza a lista da Pessoa C neste documento |
| 28/12 | `6128c6e` | Cristiana Pinto | Limiar configurável (E01), tópico MQTT (E05), discovery de subscription (E09, E10) e humidade só de 0 a 100 (E12) |
| 28/12 | `2f0d187` | Cristiana Pinto | Sensor: a humidade varia pouco entre leituras |
| 28/12 | `65fa811` | Cristiana Pinto | Pequenos acertos na válvula |

Os seis commits de merge (`8e460f1`, `f768344`, `143fbcb`, `a7406e3`, `0e8e22d`, `9d6eed7`) não trazem trabalho próprio.
