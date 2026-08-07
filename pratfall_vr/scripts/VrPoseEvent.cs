using Godot;

public struct VrPoseEvent : INetworkEvent
{
	public NetworkId NetId;
	public bool Active;
	public float Roll;
	public Vector3 LeftPosition;
	public Quaternion LeftRotation;
	public Vector3 RightPosition;
	public Quaternion RightRotation;

	public override string ToString()
	{
		return $"VrPoseEvent, NetId: {NetId}, Roll: {Roll}";
	}

	public void Serialize(ByteBufferWriter writer)
	{
		writer.Write(NetId);
		writer.Write(Active);
		writer.Write(Roll);
		writer.Write(LeftPosition);
		writer.Write(LeftRotation);
		writer.Write(RightPosition);
		writer.Write(RightRotation);
	}

	public void Deserialize(ByteBufferReader reader)
	{
		NetId = reader.ReadNetworkId();
		Active = reader.ReadBoolean();
		Roll = reader.ReadSingle();
		LeftPosition = reader.ReadVector3();
		LeftRotation = reader.ReadQuaternion();
		RightPosition = reader.ReadVector3();
		RightRotation = reader.ReadQuaternion();
	}
}
