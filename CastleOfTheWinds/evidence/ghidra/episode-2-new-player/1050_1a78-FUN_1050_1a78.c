// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1a78; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1068_1664, KERNEL::LOCALUNLOCK, FUN_1040_1f56]
// Callers: [FUN_1008_3168]

undefined2 __cdecl16far FUN_1050_1a78(void)

{
  int iVar1;
  undefined2 uVar2;
  uint *puVar3;
  int iVar4;
  
  DAT_10d8_4ef0 = FUN_1040_1f56(0x73,0x42);
  uVar2 = 0;
  if (DAT_10d8_4ef0 != 0) {
    iVar1 = LOCALLOCK(0x1040,DAT_10d8_4ef0);
    *(byte *)(iVar1 + 9) = *(byte *)(iVar1 + 9) | 0x40;
    *(byte *)(iVar1 + 9) = *(byte *)(iVar1 + 9) | 0x80;
    *(undefined2 *)(iVar1 + 0x26) = 0xf;
    *(undefined2 *)(iVar1 + 0x24) = 0xf;
    *(undefined2 *)(iVar1 + 0x18) = (undefined2 *)&DAT_10d8_4240;
    *(undefined2 *)(iVar1 + 0x1a) = 0xf;
    puVar3 = (uint *)(iVar1 + 0x28);
    iVar4 = 0;
    do {
      *puVar3 = *puVar3 ^ (byte)(*(byte *)(iVar4 + 0x56) ^ (byte)*puVar3) & 0x7f;
      puVar3 = (uint *)((int)puVar3 + 5);
      iVar4 = iVar4 + 1;
    } while (iVar4 < 0xf);
    *(byte *)(iVar1 + 0x69) = *(byte *)(iVar1 + 0x69) | 0x80;
    *(undefined1 *)(iVar1 + 0x70) = 0xd;
    LOCALUNLOCK(0x1050,DAT_10d8_4ef0);
    FUN_1068_1664();
    uVar2 = 1;
  }
  return uVar2;
}


