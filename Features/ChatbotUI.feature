@E2E
Feature: Chatbot UI Behavior
  Validate basic chatbot UI and message sending


Scenario: Chat Widget loads correctly on desktop
	Given I am on the chatbot page
	Then Verify chat widget loads correctly


Scenario: Chat Widget loads correctly on mobile
	Given I am on the chatbot page
	When I set the view port for mobile as 440 and 956
	Then Verify chat widget loads correctly


Scenario: User can send messages via input box
	Given I am on the chatbot page
	When I send the prompt "Hello"
	Then I should see a bot response


Scenario: AI responses are rendered properly in the conversation area
	Given I am on the chatbot page
	When I send the prompt "Hello"
	Then Verify bot response rendered properly


Scenario: Multilingual support for English
	Given I load test case "EN_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then Verify AI response is in eng


Scenario: Multilingual support for Arabic
	Given I load test case "AR_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then Verify AI response is in ara


Scenario: Input is cleared after sending
	Given I am on the chatbot page
	When I send the prompt "Hello"
	Then Verify input is got cleared
