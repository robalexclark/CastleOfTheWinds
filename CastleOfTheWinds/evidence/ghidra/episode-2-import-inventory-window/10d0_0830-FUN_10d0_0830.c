// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:0830; signature and types are provisional.
// Calls: []
// Callers: [INVENTORYWNDPROC]

void __cdecl16far FUN_10d0_0830(void)

{
  uint uVar1;
  uint uVar2;
  uint uVar3;
  uint uVar4;
  
  uVar2 = DAT_10d8_078c;
  uVar1 = DAT_10d8_078a;
  uVar4 = 0x78e;
  uVar3 = DAT_10d8_422e / 10 - 0x20 & ~-(uint)(DAT_10d8_422e / 10 < 0x20);
  DAT_10d8_078a = (uVar3 - 0x30 & -(uint)(uVar3 + 0x20 < 0x50)) + 0x50;
  DAT_10d8_078c = (DAT_10d8_4230 / 6 - 0x20 & ~-(uint)(DAT_10d8_4230 / 6 < 0x20)) + 0x20;
  do {
    *(undefined2 *)(uVar4 + 2) =
         (int)(((ulong)*(uint *)(uVar4 + 2) / (ulong)uVar1) * (ulong)DAT_10d8_078a);
    *(undefined2 *)(uVar4 + 6) =
         (int)(((ulong)*(uint *)(uVar4 + 6) / (ulong)uVar1) * (ulong)DAT_10d8_078a);
    *(undefined2 *)(uVar4 + 4) =
         (int)(((ulong)*(uint *)(uVar4 + 4) / (ulong)uVar2) * (ulong)DAT_10d8_078c);
    *(undefined2 *)(uVar4 + 8) =
         (int)(((ulong)*(uint *)(uVar4 + 8) / (ulong)uVar2) * (ulong)DAT_10d8_078c);
    uVar4 = uVar4 + 10;
  } while (uVar4 < 0x824);
  return;
}


