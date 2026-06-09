# Space Impact Intelligence

O Space Impact Intelligence é uma plataforma web distribuída que cataloga tecnologias derivadas da exploração espacial e analisa como elas propagam impacto pelos setores da indústria na Terra (Telecomunicações, Saúde, Agricultura, Logística, Sustentabilidade, Energia). Pesquisadores registram tecnologias derivadas do espaço, classificam o impacto delas nos setores, visualizam estatísticas agregadas em um painel e executam uma análise de propagação de impacto para qualquer tecnologia.

A plataforma é construída como uma solução distribuída em .NET Aspire 9: um orquestrador (AppHost), padrões de serviço compartilhados, uma API Web ASP.NET Core apoiada por EF Core e MySQL, e uma aplicação web ASP.NET Core MVC que consome a API exclusivamente por HTTP.

---

## 1. O Conceito Original: Axis — Causal Cascade Engine

O projeto começou como **Axis — Causal Cascade Engine**, uma ideia ambiciosa para prever *reações em cadeia* desencadeadas por grandes eventos mundiais.

A visão original era ingerir grandes volumes de **dados globais** (indicadores econômicos, eventos geopolíticos, sinais de cadeia de suprimentos, dados climáticos, movimentos de mercado) e aplicar **modelos de machine learning** para prever como um único evento significativo se propagaria para fora — em cascata de um setor ou região para o próximo. Em outras palavras, o Axis pretendia modelar causalidade em escala: dado um evento, prever a cascata de consequências subsequentes em sistemas interconectados, classificando quais setores seriam atingidos primeiro, com mais força e com qual nível de confiança.

O objetivo intelectual central era a *previsão de cascata causal*: não apenas "o que aconteceu", mas "o que acontece a seguir, com quem e por causa disso".

## 2. Da Previsão por ML à Pontuação Determinística (Justificativa da Adaptação)

A visão completa do Axis depende de pipelines de dados substanciais, modelos de ML treinados e avaliação contínua de modelos.

Para preservar o *espírito* do Axis — modelar como o impacto se propaga pelos setores — mantendo-o entregável e verificável, o conceito de previsão por machine learning foi **reimplementado como propagação de impacto determinística, baseada em pontuação e orientada por pesos de relacionamento armazenados**.

Em vez de um modelo treinado opaco, a plataforma armazena **relações de impacto** explícitas entre uma tecnologia e os setores que ela afeta, cada uma carregando um peso `ImpactLevel` (`Low`, `Medium`, `High`). O motor de análise mapeia esses níveis para pesos numéricos e calcula, de forma determinística, o **setor primário** de uma tecnologia, seus **impactos secundários** e uma pontuação de **confiança**. O resultado é:

- **Reproduzível** — as mesmas entradas sempre produzem a mesma saída, o que é essencial para correção e revisão.
- **Transparente** — cada pontuação remete diretamente aos pesos de relacionamento armazenados, sem estado de modelo oculto.
- **Entregável** — cabe no prazo e evita a infraestrutura de treinamento/serviço de ML.

Essa adaptação mantém o coração conceitual do Axis (propagação causal de impacto pelos setores) trocando a inferência probabilística por ML por uma regra de pontuação auditável.

### Regra de pontuação determinística

- Cada nível de `ImpactRelation` mapeia para um peso: **Low = 1, Medium = 2, High = 3**.
- A pontuação de impacto de uma categoria é a soma dos pesos mapeados das relações da tecnologia para aquela categoria.
- **Setor primário** = a categoria com a maior pontuação de impacto (empates resolvidos pelo menor `CategoryId`).
- **Impactos secundários** = as demais categorias com pontuação > 0, ordenadas por pontuação decrescente (empates por `CategoryId` crescente).
- **Confiança** = `round(pontuaçãoDoSetorPrimário / somaDasPontuaçõesDeTodasAsCategorias * 100)`, um inteiro de 0 a 100.
- Uma tecnologia sem relações de impacto retorna um setor primário vazio, uma lista de secundários vazia e confiança 0.

---

## 3. Arquitetura

A solução é orquestrada pelo .NET Aspire. O AppHost provisiona o MySQL e inicia os projetos da API e da Web com descoberta de serviços, telemetria e verificações de saúde compartilhadas, fornecidas pelo ServiceDefaults. A aplicação Web nunca conversa diretamente com o banco de dados — ela acessa os dados apenas por meio da API, via HTTP com descoberta de serviços.

```mermaid
graph TD
    subgraph Aspire["SpaceImpactIntelligence.AppHost (Orquestrador)"]
        direction TB
        AH[AppHost<br/>provisiona recursos<br/>descoberta de serviços + telemetria]
    end

    SD[SpaceImpactIntelligence.ServiceDefaults<br/>descoberta de serviços · OpenTelemetry · verificações de saúde]

    WEB[SpaceImpactIntelligence.Web<br/>ASP.NET Core MVC<br/>Bootstrap 5 + Chart.js]
    API[SpaceImpactIntelligence.ApiService<br/>API Web ASP.NET Core<br/>EF Core + Pomelo MySQL · repositórios]
    DB[(MySQL<br/>spaceimpactdb)]

    AH -->|inicia / aguarda| DB
    AH -->|inicia| API
    AH -->|inicia| WEB

    WEB -->|HttpClient tipado via<br/>HTTP com descoberta de serviços| API
    API -->|EF Core| DB

    API -.referencia.-> SD
    WEB -.referencia.-> SD
```

Visão em texto da mesma topologia:

```
                    +-------------------------------+
                    |          AppHost              |
                    |  (orquestrador Aspire)        |
                    |  - provisiona o MySQL         |
                    |  - inicia apiservice + web    |
                    +---------------+---------------+
                                    |
            +-----------------------+-----------------------+
            |                       |                       |
            v                       v                       v
      +-----------+           +-----------+           +-------------+
      |  MySQL    |<----------|ApiService |<----------|    Web      |
      |spaceimpact|  EF Core  | API Web   |  HTTP /   |  app MVC    |
      |   db      |  (Pomelo) | repos     | descoberta| Bootstrap5  |
      +-----------+           +-----------+ de serviços| + Chart.js  |
                                  |  ^                 +-------------+
                                  |  |                       |
                                  v  v                       v
                         +-------------------------------------+
                         |        ServiceDefaults              |
                         | descoberta de serviços ·            |
                         | OpenTelemetry · verificações de     |
                         | saúde (referenciado por ApiService  |
                         | e Web)                              |
                         +-------------------------------------+
```

### Projetos

| Projeto | Função |
| --- | --- |
| `SpaceImpactIntelligence.AppHost` | Orquestrador Aspire. Declara o recurso MySQL, o `apiservice` e o `webfrontend`, conectando referências e a ordem de inicialização (`WaitFor`). |
| `SpaceImpactIntelligence.ServiceDefaults` | Padrões transversais compartilhados: descoberta de serviços, tracing/métricas via OpenTelemetry, logging estruturado e verificações de saúde. Referenciado tanto pela ApiService quanto pela Web. |
| `SpaceImpactIntelligence.ApiService` | API Web ASP.NET Core. EF Core + Pomelo MySQL, padrão de repositório por trás de interfaces, autenticação por cookie, hashing de senha com BCrypt, serviços de estatísticas e de análise de impacto. |
| `SpaceImpactIntelligence.Web` | Front end ASP.NET Core MVC. Consome a API por meio de `HttpClient`s tipados resolvidos via descoberta de serviços. Layout Bootstrap 5, painel com Chart.js. Sem driver de banco de dados ou string de conexão. |

---

## 4. Tecnologias Utilizadas

- **.NET Aspire 9** (Aspire.Hosting.AppHost, Aspire.Hosting.MySql) — orquestração de aplicações distribuídas
- **.NET 9 / C#** (`net9.0`)
- **API Web ASP.NET Core** — a ApiService
- **ASP.NET Core MVC** — o front end Web
- **Entity Framework Core 9** com **Pomelo.EntityFrameworkCore.MySql** — provedor de acesso a dados
- **MySQL 8.0+** — banco de dados relacional (`spaceimpactdb`)
- **BCrypt.Net-Next** — hashing de senha
- **Autenticação por cookie** com autorização baseada em claims (políticas Administrator / Researcher)
- **Bootstrap 5** — layout responsivo, navbar, sidebar, interface baseada em cards
- **Chart.js** — gráficos do painel
- **OpenTelemetry** — tracing e métricas distribuídos (via ServiceDefaults)
- **Microsoft.AspNetCore.OpenApi** — descrição da superfície da API
- **Health Checks** do ASP.NET Core (incl. verificações de saúde do EF Core)
- Padrão de repositório + injeção de dependência

---

## 5. Instruções de Configuração

### Pré-requisitos

- **.NET SDK 9.0** ou superior
- **Workload do .NET Aspire** (`dotnet workload install aspire`)
- Um cliente MySQL (opcional, para inspecionar dados ou aplicar o script manualmente): CLI `mysql`, MySQL Workbench etc.

### Compilar a partir de um clone novo

```bash
# 1. Acessar o projeto
cd axis

# 2. Restaurar dependências
dotnet restore

# 3. Compilar a solução completa
dotnet build
```

> Neste ambiente de desenvolvimento, a CLI do .NET está localizada em `/Users/thiagoav/.dotnet/dotnet`. Se o `dotnet` não estiver no seu `PATH`, substitua o caminho completo por `dotnet` nos comandos acima e abaixo (por exemplo, `/Users/thiagoav/.dotnet/dotnet build`).

---

## 6. Configuração do Banco de Dados

O esquema e os dados de exemplo ficam em **`database/mysql-script.sql`**. O script:

- Cria o banco de dados `spaceimpactdb` (utf8mb4).
- Cria as tabelas `Users`, `ImpactCategories`, `Technologies` e `ImpactRelations`, incluindo a restrição única de `Email`, as três chaves estrangeiras e as restrições CHECK de `Role` / `ImpactLevel` / `CreationYear`.
- Insere as **seis categorias de impacto** (Health, Agriculture, Logistics, Sustainability, Energy, Telecommunications), tecnologias de exemplo, relações de impacto de exemplo e usuários de exemplo (com hashes de senha BCrypt).

### Duas formas de obter um banco de dados populado

**Opção A — Deixar o Aspire provisionar o MySQL (padrão para desenvolvimento local).**
Quando você executa o AppHost, o Aspire inicia um contêiner MySQL e cria o banco de dados `spaceimpactdb` (o AppHost usa um volume de dados para que os dados persistam entre execuções). Para carregar o esquema e os dados de seed nessa instância, conecte-se ao MySQL provisionado pelo Aspire (encontre host/porta e credenciais no painel do Aspire) e execute o script:

```bash
mysql -h <host> -P <port> -u root -p < database/mysql-script.sql
```

**Opção B — Aplicar o script ao seu próprio servidor MySQL.**
Se você apontar a API para uma instância MySQL existente, crie o esquema e carregue os dados de exemplo executando o script diretamente:

```bash
mysql -u root -p < database/mysql-script.sql
```

Em qualquer caso, o script é idempotente na criação de tabelas (`CREATE TABLE IF NOT EXISTS`) e popula ao menos uma linha em cada tabela, além das seis categorias de impacto obrigatórias.

---

## 7. Executando a Solução (via Aspire AppHost)

Execute toda a aplicação distribuída por meio do Aspire AppHost. Ele inicia o MySQL, a API e o front end Web em conjunto e abre o painel do Aspire para logs, traces e saúde dos recursos.

```bash
dotnet run --project SpaceImpactIntelligence.AppHost
```

> Neste ambiente, use o caminho completo da CLI caso o `dotnet` não esteja no seu `PATH`:
> `/Users/thiagoav/.dotnet/dotnet run --project SpaceImpactIntelligence.AppHost`

O que acontece na inicialização:

1. O Aspire provisiona o recurso **MySQL** (`spaceimpactdb`) e aguarda até que ele esteja pronto.
2. A **ApiService** (`apiservice`) inicia assim que o MySQL está pronto e se conecta via EF Core.
3. O front end **Web** (`webfrontend`) inicia assim que a API está pronta e resolve o endpoint da API por meio da descoberta de serviços.
4. A URL do **painel do Aspire** é exibida no console — abra-a para ver todos os recursos, logs estruturados, traces distribuídos e métricas de requisição.

Abra a URL do front end Web (mostrada no painel do Aspire) e faça login com uma das contas de exemplo abaixo.

---

## 8. Papéis e Credenciais de Exemplo

A plataforma oferece dois papéis, aplicados por políticas de autorização baseadas em claims na API e refletidos na interface Web.

| Papel | Permissões |
| --- | --- |
| **Administrator** | Acesso total: **criar, editar e excluir** tecnologias, categorias e usuários, além de todas as operações de visualização/busca. As rotas de gerenciamento de usuários (`/api/users`) são exclusivas de Administrator. |
| **Researcher** | Apenas **visualizar e buscar**: ler tecnologias, categorias, estatísticas e análise de impacto. As ações de criar / editar / excluir não estão disponíveis. |

### Contas de exemplo

O script de banco de dados popula dois usuários. A senha de exemplo em texto puro para ambos é **`Password123`** (armazenada apenas como hash BCrypt).

| E-mail | Papel | Senha |
| --- | --- | --- |
| `admin@spaceimpact.local` | Administrator | `Password123` |
| `researcher@spaceimpact.local` | Researcher | `Password123` |

---

## 9. Rotas da API

Todas as rotas são servidas pela ApiService sob `/api`. A autenticação é baseada em cookie. "Auth" indica a política aplicada:

- **Anonymous** — não requer autenticação.
- **Authenticated** — qualquer usuário autenticado.
- **Researcher ou Administrator** — acesso de leitura para qualquer um dos papéis.
- **Administrator only** — restrito ao papel Administrator.

### Autenticação

| Método | Caminho | Auth | Descrição |
| --- | --- | --- | --- |
| `POST` | `/api/auth/login` | Anonymous | Autentica com e-mail/senha; emite um cookie de autenticação (expira 30 minutos após a emissão). Falhas retornam um 401 genérico que não revela qual credencial estava incorreta. |
| `POST` | `/api/auth/logout` | Authenticated | Limpa o cookie de autenticação do usuário atual. |

### Tecnologias

| Método | Caminho | Auth | Descrição |
| --- | --- | --- | --- |
| `GET` | `/api/technologies` | Researcher ou Administrator | Lista todas as tecnologias (lista vazia quando não houver nenhuma). |
| `GET` | `/api/technologies/{id}` | Researcher ou Administrator | Obtém uma tecnologia por id; 404 quando não encontrada. |
| `POST` | `/api/technologies` | Administrator only | Cria uma tecnologia; 201 com o recurso criado, 400 em falha de validação. |
| `PUT` | `/api/technologies/{id}` | Administrator only | Atualiza uma tecnologia existente; 200 atualizada, 400 inválida, 404 quando não encontrada. |
| `DELETE` | `/api/technologies/{id}` | Administrator only | Exclui uma tecnologia; 204 em caso de sucesso, 404 quando não encontrada. |
| `GET` | `/api/technologies/stats` | Researcher ou Administrator | Estatísticas agregadas: `totalTechnologies`, `totalCategories`, `totalUsers`, `mostImpactedSector`. |
| `GET` | `/api/technologies/{id}/impact-analysis` | Researcher ou Administrator | Análise de impacto determinística: `primarySector`, `secondaryImpacts`, `confidence`; 404 quando a tecnologia não existe. |

### Categorias

| Método | Caminho | Auth | Descrição |
| --- | --- | --- | --- |
| `GET` | `/api/categories` | Researcher ou Administrator | Lista todas as categorias de impacto. |
| `GET` | `/api/categories/{id}` | Researcher ou Administrator | Obtém uma categoria por id; 404 quando não encontrada. |
| `POST` | `/api/categories` | Administrator only | Cria uma categoria (Name não vazio); 201 criada, 400 inválida. |
| `PUT` | `/api/categories/{id}` | Administrator only | Atualiza uma categoria (Name não vazio); 200 atualizada, 400 inválida, 404 quando não encontrada. |
| `DELETE` | `/api/categories/{id}` | Administrator only | Exclui uma categoria; 204 em caso de sucesso, 404 quando não encontrada. |

### Usuários (apenas Administrator)

| Método | Caminho | Auth | Descrição |
| --- | --- | --- | --- |
| `GET` | `/api/users` | Administrator only | Lista todos os usuários (o hash de senha nunca é retornado). |
| `GET` | `/api/users/{id}` | Administrator only | Obtém um usuário por id; 404 quando não encontrado. |
| `POST` | `/api/users` | Administrator only | Cria um usuário (senha armazenada como hash BCrypt); 201 criado, 400 inválido. |
| `PUT` | `/api/users/{id}` | Administrator only | Atualiza um usuário; 200 atualizado, 400 inválido, 404 quando não encontrado. |
| `DELETE` | `/api/users/{id}` | Administrator only | Exclui um usuário; 204 em caso de sucesso, 404 quando não encontrado. |

---

## 10. Funcionalidades do Painel

A página inicial da Web é um painel no estilo admin construído com Bootstrap 5 e Chart.js. Ele obtém todos os dados a partir da API.

- **Cards de resumo** — quatro cards exibindo **Total de Tecnologias**, **Total de Categorias**, **Total de Usuários** e **Setor Mais Impactado**, populados a partir de `GET /api/technologies/stats`. Se as estatísticas não puderem ser obtidas, os cards exibem uma indicação de erro enquanto o restante da página continua sendo renderizado.
- **Gráfico de tecnologias por categoria** — um gráfico Chart.js que visualiza quantas tecnologias pertencem a cada categoria de impacto.
- **Gráfico de distribuição de impacto por setor** — um gráfico Chart.js que visualiza o impacto agregado entre os setores.
- **Tabela de tecnologias recentes** — uma tabela responsiva que lista no máximo as **5 tecnologias criadas mais recentemente**, ordenadas da mais recente para a menos recente.
- **Painel de análise de impacto** — selecionar uma tecnologia popula este painel a partir de `GET /api/technologies/{id}/impact-analysis`, mostrando o **setor primário**, os **impactos secundários** e a **confiança** da tecnologia. Se a análise não puder ser obtida, o painel exibe uma indicação de erro enquanto o restante da página continua sendo renderizado.

Cada gráfico e o painel de análise de impacto degradam de forma elegante: uma falha ao buscar uma seção mostra um erro inline sem quebrar o restante do painel.

---

## 11. Integrantes

| Nome | RM | GitHub |
| --- | --- | --- |
| Diana Letícia de Souza Inocêncio | RM553562 |
| João Viktor Carvalho de Souza | RM552613 |
| Victor Augusto Pereira dos Santos | RM553518 |
