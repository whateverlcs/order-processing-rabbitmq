# Order Processing

<p align="center">
  <img alt="GitHub language count" src="https://img.shields.io/github/languages/count/whateverlcs/order-processing-rabbitmq?color=black">
  
  <img alt="GitHub Size Repository" src="https://img.shields.io/github/repo-size/whateverlcs/order-processing-rabbitmq?color=black">
    
  <img alt="GitHub Last Commit" src="https://img.shields.io/github/last-commit/whateverlcs/order-processing-rabbitmq?color=black">
  
  <img alt="GitHub Stars Repository" src="https://img.shields.io/github/stars/whateverlcs/order-processing-rabbitmq?style=social">
</p>


Sistema criado para prática/aprimoramento nos conceitos de mensageria, no qual realizará o processamento assíncrono de pedidos, criando no banco o pedido no banco e através de um Worker com o RabbitMQ processa o mesmo, alterando o seu status 

## Como usar

1. Clone o repositório: `git clone https://github.com/whateverlcs/order-processing-rabbitmq`.
2. Acesse `OrderProcessing`
3. Inicie a Infraestrutura rodando no console: `docker-compose up -d`.
4. Acesse `OrderProcessing.API` e rode `dotnet run` no console.
5. Acesse `OrderProcessing.Worker` e rode `dotnet run` no console.

## Ferramentas Utilizadas

- .NET
- Docker
- RabbitMQ
- XUnit/Moq
