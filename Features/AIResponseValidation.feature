@E2E
Feature: AI Response Validation (Semantic)
  Validate that AI responses semantically match reference answers using embeddings


Scenario: Verify responses are not hallucinated - English
	Given I load test case "EN_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then the AI response should be semantically similar to the reference answer


Scenario: Verify responses are not hallucinated - Arabic
	Given I load test case "AR_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then the AI response should be semantically similar to the reference answer


Scenario: Verify responses stay consistent for similar intent in both English and Arabic
	Given I load test case "AR_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	When I convert response to english
	Given I load test case "EN_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then response should have cross language consistency


Scenario: Verify response formatting is clean - no broken HTML or incomplete thoughts
	Given I load test case "EN_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt
	Then response should have no broken HTML
	Then response should have no incomplete thoughts


Scenario: Verify Loading states
	Given I load test case "EN_EmiratesID_Renewal"
	When I ask the chatbot with the test prompt and wait for loading state
	Then response should have loading state


Scenario: Verify fallback messages
	When I ask the chatbot with the manual message as asdfgh123###!!!error_test
	Then response should have proper fallback message
