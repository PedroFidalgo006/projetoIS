# SOLID — Documentação do projeto

Integração de Sistemas, 2026/2027. Estado em 27/12/2026: branch `main` no commit `ff8bc41`, mais a correção do E07 nas applications (secção 4), que ainda não tem commit.

Este documento mostra o que cada pessoa fez, o que falta e os erros encontrados quando se compara o projeto com o enunciado. É um documento interno do grupo. Para o relatório passam só a secção 7 (comandos cURL) e a secção 3 (base para o apêndice "quem fez o quê").

1. [Resumo](#1-resumo)
2. [Estado das tarefas R01 a R25](#2-estado-das-tarefas-r01-a-r25)
3. [O que cada pessoa fez e o que lhe falta](#3-o-que-cada-pessoa-fez-e-o-que-lhe-falta)
4. [Alterações da Pessoa B (R13, R14 e applications)](#4-alterações-da-pessoa-b-r13-r14-e-applications)
5. [Erros encontrados](#5-erros-encontrados)
6. [O que falta para entregar](#6-o-que-falta-para-entregar)
7. [R19: comandos cURL de applications e channels](#7-r19-comandos-curl-de-applications-e-channels)
8. [Como correr e como foi testado](#8-como-correr-e-como-foi-testado)
9. [Histórico de commits](#9-histórico-de-commits)

## 1. Resumo

O middleware funciona: CRUD e discovery dos quatro recursos, nomes únicos, notificações por HTTP e por MQTT. O fluxo sensor → middleware → válvula também funciona de ponta a ponta.

O que ainda tira nota, por ordem de importância:

1. **O limiar da válvula não se pode configurar.** Está fixo a 40 % no código e o enunciado pede que o utilizador o configure (E01).
2. **Uma notificação que falha o XSD abre ou fecha a válvula na mesma.** O enunciado diz que essas notificações são inválidas (E02).
3. **Nada é apagado por `dt-expiration`** (R10, 5 % da nota), e por isso também não há notificação ao expirar (R11).
4. **O Swagger está sem documentação** (R12). O enunciado diz que a qualidade desta documentação é avaliada.
5. **Um nome com acentos num data-record ou numa subscription dá erro 500** (E03).
6. **Apagar um data-record chamado `.` apaga o channel inteiro** (E07).
7. **Não há relatório no repositório**, e vale 15 %.

Pesos do enunciado e estado de cada critério:

| Critério | Peso | Estado |
|---|---|---|
| CRUD + discovery de application | 15 % | Feito |
| CRUD + discovery de channel | 15 % | Feito. Falta recusar os nomes `.`, `..` e com `/` (E07) |
| CRUD + discovery de data-record | 15 % | Feito, com erros em nomes com acentos (E03), em maiúsculas/minúsculas (E04) e nos nomes do E07 |
| CRUD + discovery de subscription | 15 % | Feito, com erros em nomes com acentos (E03), no discovery inválido (E09) e nos nomes do E07 |
| Remoção automática por `dt-expiration` | 5 % | Por fazer (R10) |
| Aplicação de teste (sensor e válvula) | 20 % | Sensor completo. Na válvula faltam E01 e E02 |
| Relatório | 15 % | Só existe a parte dos cURL de applications e channels (secção 7) |

## 2. Estado das tarefas R01 a R25

| Tarefa | Pessoa | Estado | Notas |
|---|---|---|---|
| R01 Nomes únicos | C | Feito | Nome vazio ou repetido gera um nome novo |
| R02 Acesso só por resource-name | C | Feito | Usar o id da BD no URL dá 404 |
| R03 Discovery num data-record e nome `subs` | C | Feito | Devolve `[]`; criar `subs` dá 400 |
| R04 Discovery nos níveis de cima | A | Feito | Os 4 tipos funcionam na raiz e na application |
| R05 Validar `dt-expiration` | A | **Incompleto** | Valida ISO 8601, mas o vazio sai `""` no POST e `null` no GET (E06) |
| R06 Disparar notificações | C | Feito | Falha quando o DELETE usa outra capitalização (E04) |
| R07 Envio por HTTP | C | Feito | |
| R08 Envio por MQTT | D | **Incompleto** | O tópico tem uma `/` a mais no início (E05) |
| R09 Formato da notificação | D | Feito | O código entrou no commit `7f259fe`, da Pessoa C |
| R10 Remoção automática | B | **Por fazer** | Depende do R05 (secção 6) |
| R11 Notificação ao expirar | B | **Por fazer** | Depende do R06 e do R10 (secção 6) |
| R12 Swagger | A | **Por fazer** | 14 operações sem descrição; só aparece o código 200 (E08) |
| R13 Sensor: registo ao arrancar | B | Feito | Secção 4 |
| R14 Sensor: medições | B | Feito | Secção 4 |
| R15 Válvula: registo ao arrancar | D | Feito | Cria application, channel e subscription MQTT |
| R16 Válvula: limiar | D | **Incompleto** | A decisão está certa, mas o limiar não é configurável (E01) |
| R17 XSD | C | Feito | `Other/notification.xsd` |
| R18 Válvula: XML | C | Feito | Grava e valida, mas ignora o resultado da validação (E02) (CORRIGIDO) |
| R19 Relatório: cURL application/channel | B | Feito | Secção 7 |
| R20 Relatório: cURL data-record/subscription | D | Não está no repositório | |
| R21 Relatório: arquitetura e BD | A | Não está no repositório | |
| R22 Relatório: apps e notificações | D | Não está no repositório | |
| R23 Teste de integração | B + todos | Por fazer | O fluxo já foi experimentado com sucesso (secção 8); falta o teste final do grupo |
| R24 Preparar a entrega | A | Por fazer | Depende do R23 (secção 6) |
| R25 Perguntas ao professor | D | Sem registo no repositório | Perguntas em aberto na secção 6 |

## 3. O que cada pessoa fez e o que lhe falta

A coluna "Pessoa" segue a divisão de `SOLID_tarefas_fase2.docx` e, na fase 1, a de `endpoints.txt`. Os commits são os do histórico do Git.

### Pessoa A — Cristiana Pinto

**Feito**
- Base da API: controllers, Swagger ativo e porta 8765 (`d69888e`).
- `.gitignore` e limpeza dos ficheiros `bin/` e `obj/` que estavam no repositório (`e7a31a7`).
- Correção da base de dados: índices únicos e dados de exemplo criados no arranque; `seed.sql` passou a procurar o `channel1` dentro da `app1` (`18190de`).
- R04, discovery dos 4 tipos na raiz e na application (`eb0f87b`).
- Endpoints de channel, segundo a divisão da fase 1. No Git aparecem no commit `e4c5f9c`, de Pedro Fidalgo. **Confirmar em grupo quem os fez**, porque o apêndice do relatório tem de dizer.

**Falta:** acabar o R05 (E06), R12 (E08), R21 e R24.

**Erros na sua área:** E06, E07 (channel), E08, E10 (raiz), E13, E14.

### Pessoa B — Daniel Synchak

**Feito**
- Endpoints GET, POST, PUT e DELETE de application (`dac4b79`), depois passados para `SolidDatabase.cs` na reorganização `4e816da`.
- R13 e R14 no MoistureSensor, respostas de erro de application em JSON e R19 (`ff8bc41`; secções 4 e 7).
- Correção do E07 na criação de applications (secção 4, por fazer commit).

**Falta:** R10, R11 e R23. Ficaram de fora porque dependem de tarefas de outras pessoas.

**Erros na sua área:** nenhum dos encontrados está em aberto. Os cinco problemas do sensor, as respostas de erro em texto simples e os nomes inválidos de application (E07) estão corrigidos (secção 4).

### Pessoa C — Pedro Fidalgo

**Feito**
- Criação do projeto e da solução (`b5c1a44`, `057daf8`, `9b4cdcd`).
- `schema.sql`, `seed.sql`, `identification.txt` e as primeiras interfaces das duas apps (`8979350`).
- Endpoints de data-record e criação de subscriptions, com validação ISO 8601 (`27ba470`).
- Nomes das tabelas e colunas iguais aos do enunciado (`e4c5f9c`) e SQL separado do controller (`4e816da`).
- Interfaces atuais das apps (`796faec`).
- Sensor ligado à API, nomes únicos, notificações e envio por HTTP (`7f259fe`).
- R02, R03, R17 e R18 (`a1bb1c3`).
- E03 (`28a7363`).
- E04 (`15563c7`).
- E07 (`3fc3979`).
- E10 (`33528ae`).
- E11 (`596ae60`).
- R18 (E02) (`4972afd`).


**Falta:** 

**Erros na sua área:** E13.


### Pessoa D — Paulo Dalot (no Git, `wlovedallot`)

**Feito**
- Discovery na raiz e GET/DELETE de subscription (`c0350b5`).
- R08, envio por MQTT (`61a7ad3`).
- R15 e R16: a válvula regista-se sozinha, recebe por MQTT em vez de HTTP, volta a ligar se o broker cair e decide com um só limiar (`38c397a`).

**Falta:** acabar o R08 (E05) e o R16 (E01); R20, R22 e R25.

**Erros na sua área:** E01, E05, E09, E10, E12, E13.

## 4. Alterações da Pessoa B (R13, R14 e applications)

### O que estava mal no sensor

| Antes | O enunciado / a tarefa pede | Agora |
|---|---|---|
| Enviava de 5 em 5 segundos | Uma medição por segundo | Temporizador de 1 segundo |
| O valor vinha de um slider parado em 42 | O sensor gera o valor, de 0 a 100 % | `_random.Next(0, 101)` |
| Só criava a application e o channel no primeiro envio | Registo ao arrancar (R13) | Feito no evento `Loaded` da janela |
| Se o channel fosse apagado, dava erro 404 até reiniciar a app | — | Volta a criá-lo no envio seguinte |
| Dizia sempre "Ligado ao middleware", mesmo com a API desligada | — | Mostra o estado real do último envio |

### Como funciona o código

Tudo está em [MainWindow.axaml.cs](Project/Solid.MoistureSensor/Views/MainWindow.axaml.cs), com o que foi dado nas aulas: `HttpClient` (Ficha 3), `Loaded += async (_, _) => ...` (Ficha 6) e o `DispatcherTimer` indicado no documento das tarefas.

1. Ao abrir, a janela chama `SendReadingAsync()`. O temporizador chama o mesmo método a cada segundo.
2. `SendReadingAsync()` gera o valor, mostra-o e chama `EnsureResourcesAsync()`.
3. `EnsureResourcesAsync()` (R13) faz GET à application e ao channel. Só faz POST se a resposta for 404. Depois de correr bem, `_resourcesEnsured` evita repetir estes pedidos.
4. O valor segue num POST de um data-record com `content-type: text/plain` e `content` igual ao número.

Perguntas prováveis na discussão:

- **Porquê `Next(0, 101)`?** O limite superior não está incluído. Com 100, o valor 100 % nunca saía.
- **Porquê `DispatcherTimer`?** Corre na thread da interface, por isso pode mudar os textos diretamente.
- **Para que serve `_isSending`?** Se um envio demorar mais de um segundo, impede que outro comece por cima. A leitura desse segundo é mostrada mas não é enviada.
- **Porquê `text/plain`?** A válvula lê o `content` como um número inteiro. Enviar JSON obrigava a mudar também a válvula.
- **E se a API estiver desligada?** O erro aparece na lista de envios e o sensor tenta de novo no segundo seguinte.

### Respostas de erro de application

O enunciado diz que "all data exchanged through the REST API must use the JSON format". Os quatro endpoints de application devolviam os erros em texto simples. Passaram a devolver `{ "error": "..." }`, o formato que os endpoints de channel já usavam. São 11 linhas em [SolidController.cs](Project/Solid.Api/Controllers/SolidController.cs) e os códigos HTTP não mudaram. As duas do discovery dentro de `GET /api/solid/{app}` são do R04 e foram mudadas também, para o endpoint não ficar com dois formatos.

### Nomes inválidos de application (E07)

O `POST /api/solid` aceitava nomes que depois não funcionam no URL. Criar a application `a/b` devolvia 201, mas o GET, o PUT e o DELETE dela davam 404, por isso ficava na base de dados sem se conseguir abrir nem apagar. O mesmo acontecia com `.` e `..`, que num URL querem dizer "esta pasta" e "a pasta de cima".

Agora o POST responde `400` e não cria nada. A verificação está em `CreateApplication`, em [SolidController.cs](Project/Solid.Api/Controllers/SolidController.cs#L78):

```csharp
if (name is not null && (name.Contains('/') || name.Trim() is "." or ".."))
    return BadRequest(new { error = "'resource-name' não pode conter '/' nem ser '.' ou '..'." });
```

Perguntas prováveis na discussão:

- **Porquê recusar em vez de gerar um nome?** O enunciado só manda gerar um nome quando ele falta ou está repetido. Aqui o pedido está errado, e o cliente deve saber isso.
- **Porquê só estes nomes?** Foram testados também acentos, espaços, `%`, `?`, `#`, `+`, `&` e aspas. Todos funcionam, porque o nome é codificado com `Uri.EscapeDataString`.
- **Porquê `name is not null`?** O nome é opcional. Sem ele, a API continua a gerar um.

## 5. Erros encontrados

Todos foram confirmados com o programa a correr, exceto onde diz "visto no código". Só o E07 foi corrigido, e apenas nas applications, que são da Pessoa B. Os restantes estão na área de outras pessoas e continuam em aberto.

### Graves: contrariam o enunciado ou perdem dados

**E01 — O limiar da válvula não é configurável** (Pessoa D, R16)
- Onde: [WaterValve/MainWindow.axaml.cs, linha 27](Project/Solid.WaterValve/Views/MainWindow.axaml.cs#L27), `const int Threshold = 40`; o "40 %" também está escrito à mão no XAML, linhas 31 e 35.
- Enunciado: "allow the user to configure a humidity threshold".
- Correção: trocar os dois textos por um `NumericUpDown` de 0 a 100 e ler o valor dele em `OnReading`, que já corre na thread da interface.

**E02 — Notificações inválidas mexem na válvula** (Pessoa C, R18)
- Onde: [WaterValve/MainWindow.axaml.cs, linha 239](Project/Solid.WaterValve/Views/MainWindow.axaml.cs#L239). `SaveAndValidateNotificationXml` não devolve o resultado da validação.
- Teste: uma notificação com `event` igual a `xpto` e humidade 5 apareceu como "XML inválido" e a válvula abriu.
- Enunciado: "Notifications that do not conform to the schema will be considered invalid".
- Correção: o método passa a devolver `bool` e `HandleNotification` termina quando for `false`. Gravar o ficheiro inválido é aceitável, porque o enunciado pede para guardar todas as notificações.

**E03 — Nomes com acentos dão erro 500** (Pessoa C)
- Onde: [SolidController.cs, linhas 228 e 252](Project/Solid.Api/Controllers/SolidController.cs#L228). O caminho vai para o cabeçalho `Location` sem ser codificado, e os cabeçalhos HTTP não aceitam acentos.
- Teste: criar o data-record `medição` devolve 500, mas o registo fica criado e a notificação é enviada. O mesmo erro acontece com uma subscription.
- Correção: usar `Uri.EscapeDataString(...)` em cada nome, como já se faz em applications e channels.

**E04 — Apagar um data-record ignora maiúsculas e minúsculas** (Pessoa C)
- Onde: [SolidDatabase.cs, linhas 534 a 540](Project/Solid.Api/utils/SolidDatabase.cs#L534), com `UPPER(...)`. O `FindChannel` (linhas 429 e 430) faz o mesmo.
- Teste 1: com `abc` e `ABC` no mesmo channel, apagar `abc` apaga os dois e só avisa de um.
- Teste 2: com `xyz` criado, `DELETE .../XYZ` apaga-o e não envia notificação nenhuma.
- Teste 3: um POST em `/T1/C1` cria o recurso em `/t1/c1`, mas o GET do mesmo URL dá 404.
- Correção: tirar os `UPPER()`. Os GET já comparam o nome exato.

**E05 — O tópico MQTT começa com `/`** (Pessoa D, R08)
- Onde: [SolidController.cs, linha 295](Project/Solid.Api/Controllers/SolidController.cs#L295) e [WaterValve/MainWindow.axaml.cs, linha 40](Project/Solid.WaterValve/Views/MainWindow.axaml.cs#L40).
- Teste: o Mosquitto recebe em `/api/solid/app1/channel1`. O exemplo do enunciado é `api/solid/app-xx/channel-yy`, sem a barra. Em MQTT são tópicos diferentes, por isso um cliente que siga o enunciado não recebe nada.
- Correção: tirar a barra nos **dois** sítios e no mesmo commit. Se mudar só um, a válvula deixa de receber.

**E06 — `dt-expiration` vazio tem dois valores** (Pessoa A, R05)
- Onde: [SolidDatabase.cs](Project/Solid.Api/utils/SolidDatabase.cs#L486). O POST devolve `""` (linhas 486 e 590) e o GET devolve `null` (linhas 522 e 647).
- Correção: usar `""` nos dois. O enunciado define a propriedade como `<string>` e fala em deixá-la vazia.

**E07 — Nomes com `/`, `.` ou `..` criam recursos inacessíveis** (Pessoa A em channel, C em data-record e subscription; **corrigido** em application, Pessoa B)
- Onde: [SolidController.cs](Project/Solid.Api/Controllers/SolidController.cs#L172), em `CreateChannel` e `PostDataRecordOrSubscription`.
- Teste 1: criar um channel, um data-record ou uma subscription com o nome `a/b` devolve 201, mas o GET desse caminho dá 404.
- Teste 2: com um data-record chamado `.`, `DELETE /api/solid/app1/channel1/.` **apaga o `channel1` inteiro**. Com um channel chamado `.`, o DELETE apaga a `app1`. O servidor trata o `.` do URL como "esta pasta".
- Correção: a mesma verificação das applications (secção 4), com `postRequest.Name` em vez de `name`. Em `CreateChannel`, antes de `db.CreateChannel`; em `PostDataRecordOrSubscription`, antes do ponto 2, para servir os dois tipos.

**E08 — Swagger sem documentação** (Pessoa A, R12)
- Teste: as 14 operações aparecem sem descrição e só com o código 200, quando a API também devolve 201, 204, 400 e 404. Nos POST e PUT de application e no PUT de channel, o body aparece vazio.
- Correção: descrições com `/// <summary>`, `[ProducesResponseType]` para cada código e exemplos de body.

### Médios

**E09 — Discovery inválido numa subscription é aceite** (Pessoa D). `solid-discovery: lixo` devolve 200 com `[]`; nos outros níveis devolve 400. Onde: `SolidController.cs`, linhas 138 e 139. Correção: a mesma verificação que já existe no data-record, linhas 162 a 164.

**E10 — Ainda há 7 respostas de erro em texto simples.** Em `SolidController.cs`: linhas 27 e 31 (raiz, Pessoas D e A), 136 (Pessoa D), 149, 158, 164 e 264 (Pessoa C). Correção: `new { error = ... }`.

**E11 — A API aceita `tipo` em vez de `res-type`** (Pessoa C). Um POST só com `"tipo": "data-record"` devolve 201, e o enunciado diz que `res-type` é obrigatório. Correção: apagar a propriedade `Tipo` de `SolidPostRequest.cs` e o `?? postRequest?.Tipo` da linha 175.

**E12 — A válvula aceita humidades impossíveis** (Pessoa D). Com 500 fechou e com -7 abriu. Correção: em `TryExtractHumidity`, aceitar só de 0 a 100.

### Pequenos: limpeza

**E13 — Código e ficheiros que não servem**
- `Library/` e `.local/`: ficheiros pessoais do computador, entraram no commit `7f259fe`. Apagar antes da entrega.
- `bd.txt`: ainda tem os nomes antigos das tabelas (`Aplicacao`, `tipo`, `descricao`).
- `SolidDatabase.cs`, a partir das linhas 153 e 189: dois métodos comentados.
- `MainViewModel.cs` nas duas apps: a janela não o usa. O do sensor tem outro `Random` e outro temporizador, o que pode confundir na discussão.
- Pacote `Microsoft.Data.Sqlite` no WaterValve: a válvula não acede à base de dados.
- O texto "Ligado ao middleware SOLID (MQTT)" da válvula é fixo, mesmo sem ligação.

**E14 — `identification.txt` incompleto** (Pessoa A). Faltam o número do grupo e o nome da unidade curricular.

### Comportamentos a decidir em grupo

- Apagar um channel ou uma application apaga os data-records que lá estão **sem enviar notificações**. O enunciado não esclarece este caso.
- Duas subscriptions com o mesmo endpoint e o mesmo evento recebem **uma** notificação, por causa do `SELECT DISTINCT`.
- A válvula grava **um ficheiro XML por notificação**, cerca de 3600 por hora com o sensor ligado. O enunciado fala em "an XML file".
- Cada notificação segue numa tarefa separada, por isso a ordem de chegada não está garantida. Num teste com dois data-records criados logo a seguir um ao outro, o segundo chegou primeiro, por MQTT e por HTTP.

### Hábitos a melhorar

- O commit `a1bb1c3` diz "R01, R02, R03, R06, R07, R17, R18 feito", mas o código de R01, R06 e R07 já tinha entrado em `7f259fe`. Um commit por tarefa torna mais fácil provar quem fez o quê.
- R08, R16 e R18 foram dados como feitos nos commits, mas cada um falha num detalhe do enunciado. Antes de escrever "feito", reler a frase do enunciado e testar esse caso.
- Depois do PR #3 os commits foram diretos para o `main`, sem ninguém rever.

## 6. O que falta para entregar

### Tarefas da Pessoa B que dependem de outros

**R10, remoção automática.** O que vem do R05 já chega para começar: a data é validada e guardada. Hoje um data-record com `dt-expiration` de 2020 continua disponível, e uma subscription expirada continua a receber notificações.

Forma simples: um método `DeleteExpired()` em `SolidDatabase` e um temporizador criado em `Program.cs`. **Atenção à comparação das datas:** a API aceita `...T23:30:00+01:00`, e comparar texto com texto dá o resultado errado. `datetime(dt_expiration) <= datetime('now')` converte tudo para UTC e funciona (testado em SQLite).

**R11, notificação ao expirar.** O `NotifySubscribers` é um método privado do controller, por isso o temporizador não o consegue chamar. Tem de passar para uma classe à parte, em acordo com a Pessoa C.

**R23, teste de integração.** Fazer depois de corrigir E01, E02 e E05, porque mudam o fluxo.

### Perguntas ao professor (R25)

1. O texto do enunciado diz que `evt` pode ser "creation, deletion, or both", mas os requisitos só aceitam 1 ou 2. Para receber os dois eventos criam-se duas subscriptions?
2. O endpoint MQTT pode ser `mqtt://localhost:1883`? A API recusa `localhost:1883`.
3. Apagar um channel deve enviar uma notificação `deletion` por cada data-record?
4. "An XML file" é um único ficheiro ou pode ser um por notificação?

### Pasta de entrega (R24)

- [ ] `identification.txt` com número do grupo e unidade curricular
- [ ] `Project/` com o código, sem `Library/` nem `.local/`
- [ ] `Report/` com o relatório em PDF ou DOCX (a pasta ainda não existe) e o apêndice com o que cada pessoa fez
- [ ] `Other/` com `notification.xsd`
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

```text
Header 'solid-discovery' em falta.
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

### Testes feitos a 27/12/2026

Os testes usaram bases de dados temporárias; a `Data/solid.db` não foi alterada. A válvula testada é a do `main`, sem alterações. Os três projetos compilam sem erros nem avisos.

| Teste ao sensor (R13 e R14) | Resultado |
|---|---|
| Abrir o sensor com a API desligada | Não fecha, mostra o erro e continua a tentar |
| Ligar a API depois | Começa a enviar sozinho |
| Contar os envios durante 10 segundos | 10 data-records, valores entre 0 e 100 |
| Apagar o `channel1` com o sensor aberto | Volta a criá-lo e continua a enviar |
| Apagar a `app1` e abrir o sensor | Cria `app1` e `channel1` |
| Fechar e abrir o sensor sem apagar nada | Não cria repetidos |
| Sensor + API + Mosquitto + válvula | A válvula recebe, grava o XML e muda de estado |

| Teste aos nomes de application (E07) | Resultado |
|---|---|
| Criar com `a/b`, `/`, `/a`, `a/`, `ção/é`, `.` e `..` | 400 em JSON e nada é criado |
| Criar com acentos, espaços e símbolos (`%`, `?`, `#`, `+`, `&`, `\`, aspas) | 201; GET, PUT e DELETE funcionam |
| Criar sem nome, com nome vazio ou repetido | 201 com um nome gerado, como antes |
| Comparar os outros endpoints antes e depois da correção | Respostas iguais |

Os comandos da secção 7 foram executados todos, pela ordem do documento, em Git Bash e em cmd. Os códigos HTTP foram os indicados.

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

Os quatro commits de merge (`8e460f1`, `f768344`, `143fbcb`, `a7406e3`) não trazem trabalho próprio.
