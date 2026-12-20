using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace WitchMendokusai
{
	public readonly struct InputRegisterData
	{
		public InputEventType InputEventType { get; }
		public InputEventResponseType InputEventResponseType { get; }
		public Action Callback { get; }
		public Action<InputAction.CallbackContext> CallbackWithContext { get; }
		public Func<bool> Condition { get; }

		public InputRegisterData(InputEventType inputEventType, InputEventResponseType inputEventResponseType, Action callback, Func<bool> condition = null)
		{
			InputEventType = inputEventType;
			InputEventResponseType = inputEventResponseType;
			Callback = callback;
			CallbackWithContext = null;
			Condition = condition;
		}

		public InputRegisterData(InputEventType inputEventType, InputEventResponseType inputEventResponseType, Action<InputAction.CallbackContext> callbackWithContext, Func<bool> condition = null)
		{
			InputEventType = inputEventType;
			InputEventResponseType = inputEventResponseType;
			Callback = null;
			CallbackWithContext = callbackWithContext;
			Condition = condition;
		}
	}

	public interface IInputStrategy
	{
		List<InputRegisterData> InputRegisterDataList { get; }
	
		// bool TryGetEventReturnConditions(InputEventType eventType, out GameConditionType[] conditions);
		bool TryGetAxisReturnConditions(InputAxisType axisType, out GameConditionType[] conditions);

		/// <summary>이 전략이 도는 동안 컴포넌트가 직접 등록한 동작 (본편 창 단축키 등) 을 막을 입력인지</summary>
		bool BlocksComponentEvent(InputEventType eventType);
	}

	public abstract class InputStrategyBase : IInputStrategy
	{
		public abstract List<InputRegisterData> InputRegisterDataList { get; }
	
		protected abstract Dictionary<InputEventType, GameConditionType[]> EventReturnConditions { get; }
		protected abstract Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions { get; }

		protected bool TryGetEventReturnConditions(InputEventType eventType, out GameConditionType[] conditions)
		{
			return EventReturnConditions.TryGetValue(eventType, out conditions);
		}

		protected bool CanExecute(InputEventType eventType)
		{
			return TryGetEventReturnConditions(eventType, out GameConditionType[] conditions) == false || GameConditionBridge.IsGameConditionAny(conditions) == false;
		}
	
		public virtual bool BlocksComponentEvent(InputEventType eventType) => false;

		public bool TryGetAxisReturnConditions(InputAxisType axisType, out GameConditionType[] conditions)
		{
			return AxisReturnConditions.TryGetValue(axisType, out conditions);
		}
	}
}